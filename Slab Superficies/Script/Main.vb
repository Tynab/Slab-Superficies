Imports System.Console
Imports System.Text.Encoding
Imports System.Windows.Forms
Imports System.Windows.Forms.DialogResult
Imports System.Windows.Forms.MessageBox
Imports System.Windows.Forms.MessageBoxButtons

Public Module Main
    ''' <summary>
    ''' Main.
    ''' </summary>
    <STAThread>
    Public Sub Main()
        OutputEncoding = UTF8
        UpgradeSettings()
        If Not ChkLic() Then
            Return
        End If
        If ChkUpd() Then
            ' The verified installer is running: exit so it can replace the files
            Return
        End If
        RunLoop()
    End Sub

    ''' <summary>
    ''' Settings are stored per version: after an update, carry over the previous version's
    ''' settings once, so the license key is not asked again.
    ''' </summary>
    Private Sub UpgradeSettings()
        Try
            If My.Settings.UpgradeRequired Then
                My.Settings.Upgrade()
                My.Settings.UpgradeRequired = False
                My.Settings.Save()
            End If
        Catch ex As Exception
            ' broken settings file: keep the defaults
        End Try
    End Sub

    ''' <summary>
    ''' Ask for the license key until it is right or the user cancels.
    ''' </summary>
    ''' <returns>True when the license is valid.</returns>
    Private Function ChkLic() As Boolean
        If My.Settings.Chk_Key Then
            Return True
        End If
        Do
            If InputBox("シリアルを入力", "ライセンスキー").Trim() = My.Resources.key_ser Then
                UpdVldLic()
                Return True
            End If
        Loop While Show("ライセンスが間違っています！", "エラー", RetryCancel, MessageBoxIcon.Error) = Retry
        ErrSty("終了するには、任意のキーを押してください...")
        ReadKey()
        Return False
    End Function
End Module
