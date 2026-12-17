Imports System.ComponentModel
Imports System.Math
Imports System.Net
Imports System.Windows.Forms

Public Class FrmUpdate
#Region "Fields"
    Private ReadOnly _wc As New TimedWebClient
    Private _lastProgress As Date
    Private _finished As Boolean
    Private _stalled As Boolean
    Private _installerStarted As Boolean

    ''' <summary>
    ''' Give up when no data has arrived for this long.
    ''' </summary>
    Private Const STALL_SECONDS As Integer = 60
#End Region

#Region "Properties"
    ''' <summary>
    ''' Update to download, set by the caller before ShowDialog.
    ''' </summary>
    Friend Property Pending As UpdateInfo

    ''' <summary>
    ''' True once the verified installer has been started; the app should then exit.
    ''' </summary>
    Friend ReadOnly Property InstallerStarted As Boolean
        Get
            Return _installerStarted
        End Get
    End Property
#End Region

#Region "Overridden"
    ' Hide sub window
    Protected Overrides ReadOnly Property CreateParams() As CreateParams
        Get
            Dim cp As CreateParams = MyBase.CreateParams
            cp.ExStyle = cp.ExStyle Or &H80
            Return cp
        End Get
    End Property

    ' Esc cancels the download (Alt+F4 also works)
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape Then
            Close()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function
#End Region

#Region "Events"
    ' Load frm
    Private Sub FrmUpdate_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblCapacity.Text = ""
        lblPercent.Text = ""
        pnlProgressBar.Width = 1
    End Sub

    ' Shown frm
    Private Sub FrmUpdate_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        FIFrm()
        If Pending Is Nothing OrElse Pending.Url Is Nothing OrElse Pending.Sha256 Is Nothing Then
            _finished = True
            Close()
            Return
        End If
        Try
            CrtDirAdv(FRNT_PATH)
            DelFileAdv(FILE_SETUP_ADR)
        Catch ex As Exception
            Fail()
            Return
        End Try
        _lastProgress = Now
        tmrMain.StrtAdv()
        AddHandler _wc.DownloadProgressChanged, AddressOf Upd_DownloadProgressChanged
        AddHandler _wc.DownloadFileCompleted, AddressOf Upd_DownloadFileCompleted
        _wc.DownloadFileAsync(Pending.Url, FILE_SETUP_ADR)
    End Sub

    ' Update download progress
    Private Sub Upd_DownloadProgressChanged(sender As Object, e As DownloadProgressChangedEventArgs)
        _lastProgress = Now
        If e.TotalBytesToReceive > 0 Then
            lblCapacity.Text = String.Format("{0} MB / {1} MB", (e.BytesReceived / 1024D / 1024D).ToString("0.00"), (e.TotalBytesToReceive / 1024D / 1024D).ToString("0.00"))
            lblPercent.Text = $"{e.ProgressPercentage}%"
            pnlProgressBar.Width = Max(1, CInt(Ceiling(e.ProgressPercentage * Width / 100D)))
        Else
            ' Server sent no size: show what has arrived so far
            lblCapacity.Text = String.Format("{0} MB", (e.BytesReceived / 1024D / 1024D).ToString("0.00"))
        End If
    End Sub

    ' Download finished: start the installer only if it arrived whole and matches its SHA-256
    Private Sub Upd_DownloadFileCompleted(sender As Object, e As AsyncCompletedEventArgs)
        tmrMain.StopAdv()
        If e.Cancelled AndAlso Not _stalled Then
            ' closed by the user
            Return
        End If
        If e.Error IsNot Nothing OrElse e.Cancelled OrElse Not IsFileSha256(FILE_SETUP_ADR, Pending.Sha256) Then
            Fail()
            Return
        End If
        Try
            Process.Start(FILE_SETUP_ADR)
            _installerStarted = True
        Catch ex As Exception
            Fail()
            Return
        End Try
        _finished = True
        Close()
    End Sub

    ' tmr main
    Private Sub TmrMain_Tick(sender As Object, e As EventArgs) Handles tmrMain.Tick
        If (Now - _lastProgress).TotalSeconds > STALL_SECONDS Then
            tmrMain.StopAdv()
            _stalled = True
            _wc.CancelAsync()
        End If
    End Sub

    ' Closing frm: closing before the end cancels the download
    Private Sub FrmUpdate_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If Not _finished Then
            tmrMain.StopAdv()
            RemoveHandler _wc.DownloadProgressChanged, AddressOf Upd_DownloadProgressChanged
            RemoveHandler _wc.DownloadFileCompleted, AddressOf Upd_DownloadFileCompleted
            _wc.CancelAsync()
        End If
        FOFrm()
    End Sub

    ' Closed frm
    Private Sub FrmUpdate_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        _wc.Dispose()
    End Sub
#End Region

#Region "Methods"
    ' Remove a bad download, tell the user and close
    Private Sub Fail()
        Try
            DelFileAdv(FILE_SETUP_ADR)
        Catch ex As Exception
            ' file still locked: the next start deletes it
        End Try
        MsgBox("アップデートのダウンロードまたは検証に失敗しました。後でもう一度お試しください。", MsgBoxStyle.MsgBoxSetForeground Or MsgBoxStyle.Exclamation, Title:="更新")
        _finished = True
        Close()
    End Sub
#End Region
End Class
