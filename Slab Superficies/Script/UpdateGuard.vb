Imports System.IO
Imports System.Net
Imports System.Security.Cryptography
Imports System.Web.Script.Serialization

''' <summary>
''' Safe update check: compares versions properly, gives up quickly on the network,
''' only accepts installers from this repo's GitHub releases and checks their SHA-256.
''' </summary>
Friend Module UpdateGuard
    ''' <summary>
    ''' Network timeout for the update check, in milliseconds.
    ''' </summary>
    Friend Const UPD_TIMEOUT_MS As Integer = 10000

    ''' <summary>
    ''' Installers must come from this path on github.com.
    ''' </summary>
    Private Const RELEASE_PATH As String = "/Tynab/Slab-Superficies/releases/download/"

    ''' <summary>
    ''' GitHub API address of one release, by tag.
    ''' </summary>
    Private Const API_RELEASE_TAG As String = "https://api.github.com/repos/Tynab/slab-superficies/releases/tags/"

    ''' <summary>
    ''' Web page of one release, by tag.
    ''' </summary>
    Private Const PAGE_RELEASE_TAG As String = "https://github.com/Tynab/slab-superficies/releases/tag/"

    ''' <summary>
    ''' A newer version found on the update server.
    ''' </summary>
    Friend NotInheritable Class UpdateInfo
        ''' <summary>
        ''' Version on the server.
        ''' </summary>
        Friend Property NewVersion As Version

        ''' <summary>
        ''' Installer address.
        ''' </summary>
        Friend Property Url As Uri

        ''' <summary>
        ''' Expected SHA-256 of the installer, lower-case hex. Nothing when no trusted hash was found.
        ''' </summary>
        Friend Property Sha256 As String

        ''' <summary>
        ''' Release page, for a manual download.
        ''' </summary>
        Friend Property PageUrl As Uri
    End Class

    ''' <summary>
    ''' WebClient whose requests give up after UPD_TIMEOUT_MS.
    ''' </summary>
    Friend NotInheritable Class TimedWebClient
        Inherits WebClient

        Public Sub New()
            Headers(HttpRequestHeader.UserAgent) = "Slab-Superficies-Updater"
        End Sub

        Protected Overrides Function GetWebRequest(address As Uri) As WebRequest
            Dim req = MyBase.GetWebRequest(address)
            req.Timeout = UPD_TIMEOUT_MS
            Dim http = TryCast(req, HttpWebRequest)
            If http IsNot Nothing Then
                http.ReadWriteTimeout = UPD_TIMEOUT_MS
            End If
            Return req
        End Function
    End Class

    ''' <summary>
    ''' Look for a newer version. Any network or format problem means no update. Safe to call off the UI thread.
    ''' </summary>
    ''' <param name="current">Version of the running app.</param>
    ''' <returns>The update, or Nothing.</returns>
    Friend Function CheckForUpdate(current As Version) As UpdateInfo
        Try
            Dim cur = Normalize(current)
            If cur Is Nothing Then
                Return Nothing
            End If
            Using wc As New TimedWebClient
                Dim remote = ParseVer(wc.DownloadString(My.Resources.link_ver))
                If remote Is Nothing OrElse remote <= cur Then
                    Return Nothing
                End If
                Dim url As Uri = Nothing
                If Not Uri.TryCreate(wc.DownloadString(My.Resources.link_app).Trim(), UriKind.Absolute, url) Then
                    Return Nothing
                End If
                Dim tag = ReleaseTag(url)
                ' The installer must sit in a release of this repo whose tag matches the announced version
                If tag Is Nothing OrElse Not remote.Equals(ParseVer(tag.TrimStart("v"c, "V"c))) Then
                    Return Nothing
                End If
                Return New UpdateInfo With {
                    .NewVersion = remote,
                    .Url = url,
                    .Sha256 = FindSha256(wc, url, tag),
                    .PageUrl = New Uri(PAGE_RELEASE_TAG & Uri.EscapeDataString(tag))
                }
            End Using
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Check a downloaded file against its expected SHA-256.
    ''' </summary>
    ''' <param name="path">File path.</param>
    ''' <param name="expected">Expected SHA-256, hex.</param>
    ''' <returns>True when the file exists and matches.</returns>
    Friend Function IsFileSha256(path As String, expected As String) As Boolean
        If Not IsSha256(expected) Then
            Return False
        End If
        Try
            Using fs = File.OpenRead(path), hasher = SHA256.Create()
                Dim actual = BitConverter.ToString(hasher.ComputeHash(fs)).Replace("-", String.Empty)
                Return String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)
            End Using
        Catch ex As Exception
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Find the installer's SHA-256: first the optional hash file next to the version file,
    ''' then the digest GitHub keeps for every release asset uploaded since mid-2025.
    ''' </summary>
    Private Function FindSha256(wc As WebClient, url As Uri, tag As String) As String
        Try
            Dim sha = wc.DownloadString(My.Resources.link_sha).Trim().ToLowerInvariant()
            If IsSha256(sha) Then
                Return sha
            End If
        Catch ex As Exception
            ' no hash file: try GitHub below
        End Try
        Try
            wc.Headers(HttpRequestHeader.Accept) = "application/vnd.github+json"
            Dim json = wc.DownloadString(API_RELEASE_TAG & Uri.EscapeDataString(tag))
            Dim release = TryCast(New JavaScriptSerializer().DeserializeObject(json), Dictionary(Of String, Object))
            Dim assets = TryCast(release?("assets"), Object())
            If assets Is Nothing Then
                Return Nothing
            End If
            For Each item In assets
                Dim asset = TryCast(item, Dictionary(Of String, Object))
                If asset Is Nothing Then
                    Continue For
                End If
                Dim dl = TryCast(GetOrNothing(asset, "browser_download_url"), String)
                Dim digest = TryCast(GetOrNothing(asset, "digest"), String)
                If dl IsNot Nothing AndAlso digest IsNot Nothing AndAlso
                    String.Equals(dl, url.AbsoluteUri, StringComparison.OrdinalIgnoreCase) AndAlso
                    digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) Then
                    Dim sha = digest.Substring(7).ToLowerInvariant()
                    Return If(IsSha256(sha), sha, Nothing)
                End If
            Next
        Catch ex As Exception
            ' no digest available
        End Try
        Return Nothing
    End Function

    ''' <summary>
    ''' Value of a JSON field, or Nothing.
    ''' </summary>
    Private Function GetOrNothing(obj As Dictionary(Of String, Object), key As String) As Object
        Dim v As Object = Nothing
        Return If(obj.TryGetValue(key, v), v, Nothing)
    End Function

    ''' <summary>
    ''' Release tag of a trusted installer address such as
    ''' https://github.com/Tynab/Slab-Superficies/releases/download/v22.11.24/Slab.Superficies.Setup.msi.
    ''' </summary>
    ''' <returns>The tag, or Nothing when the address is not a trusted installer.</returns>
    Private Function ReleaseTag(url As Uri) As String
        If url.Scheme <> Uri.UriSchemeHttps OrElse Not String.Equals(url.Host, "github.com", StringComparison.OrdinalIgnoreCase) OrElse Not url.IsDefaultPort Then
            Return Nothing
        End If
        Dim path = url.AbsolutePath
        If Not path.StartsWith(RELEASE_PATH, StringComparison.OrdinalIgnoreCase) OrElse Not path.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) Then
            Return Nothing
        End If
        Dim parts = path.Substring(RELEASE_PATH.Length).Split("/"c)
        If parts.Length <> 2 OrElse parts(0).Length = 0 OrElse parts(1).Length = 0 Then
            Return Nothing
        End If
        Return Uri.UnescapeDataString(parts(0))
    End Function

    ''' <summary>
    ''' Parse a version like 22.11.24.
    ''' </summary>
    Private Function ParseVer(text As String) As Version
        Dim v As Version = Nothing
        If text Is Nothing OrElse Not Version.TryParse(text.Trim(), v) Then
            Return Nothing
        End If
        Return Normalize(v)
    End Function

    ''' <summary>
    ''' Missing version parts count as 0, so 22.11.24 equals 22.11.24.0.
    ''' </summary>
    Private Function Normalize(v As Version) As Version
        If v Is Nothing Then
            Return Nothing
        End If
        Return New Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0))
    End Function

    ''' <summary>
    ''' True for 64 hex characters.
    ''' </summary>
    Private Function IsSha256(text As String) As Boolean
        If text Is Nothing OrElse text.Length <> 64 Then
            Return False
        End If
        For Each c In text
            If Not Uri.IsHexDigit(c) Then
                Return False
            End If
        Next
        Return True
    End Function
End Module
