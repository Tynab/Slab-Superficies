Imports System.Environment
Imports System.Environment.SpecialFolder

Friend Module Constant
    ''' <summary>
    ''' File name of the downloaded installer.
    ''' </summary>
    Friend ReadOnly FILE_SETUP_NAME As String = $"{My.Resources.app_name} Setup.msi"

    ''' <summary>
    ''' The user's roaming AppData folder.
    ''' </summary>
    Friend ReadOnly BACK_PATH As String = GetFolderPath(ApplicationData)

    ''' <summary>
    ''' This company's folder in AppData, where the installer is downloaded.
    ''' </summary>
    Friend ReadOnly FRNT_PATH As String = $"{BACK_PATH}\{My.Resources.co_name}"

    ''' <summary>
    ''' Full path of the downloaded installer.
    ''' </summary>
    Friend ReadOnly FILE_SETUP_ADR As String = $"{FRNT_PATH}\{FILE_SETUP_NAME}"
End Module
