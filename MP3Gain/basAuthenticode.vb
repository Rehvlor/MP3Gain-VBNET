'
'  basAuthenticode.vb - checks the digital (Authenticode) signature of a file
'
'  Used by the updater before it runs a downloaded installer: Windows checks that the
'  file was not changed after it was signed and that the certificate is trusted
'  (WinVerifyTrust, the check Windows itself does before running a program).
'
Option Explicit On

Imports System
Imports System.Runtime.InteropServices

Public Enum SignatureCheck
    ''' <summary>Signed, not changed since, by a trusted certificate.</summary>
    Valid
    ''' <summary>No signature at all.</summary>
    NotSigned
    ''' <summary>A signature that does not check out (file changed, certificate not trusted, revoked, expired...).</summary>
    Invalid
End Enum

Public Module basAuthenticode

    Private ReadOnly WINTRUST_ACTION_GENERIC_VERIFY_V2 As New Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE")

    Private Const WTD_UI_NONE As UInteger = 2
    Private Const WTD_REVOKE_WHOLECHAIN As UInteger = 1
    Private Const WTD_CHOICE_FILE As UInteger = 1
    Private Const WTD_STATEACTION_VERIFY As UInteger = 1
    Private Const WTD_STATEACTION_CLOSE As UInteger = 2
    Private Const WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT As UInteger = &H80UI

    Private Const TRUST_E_NOSIGNATURE As Integer = &H800B0100
    Private Const TRUST_E_SUBJECT_FORM_UNKNOWN As Integer = &H800B0003
    Private Const TRUST_E_PROVIDER_UNKNOWN As Integer = &H800B0001

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure WINTRUST_FILE_INFO
        Public cbStruct As UInteger
        Public pcwszFilePath As String
        Public hFile As IntPtr
        Public pgKnownSubject As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure WINTRUST_DATA
        Public cbStruct As UInteger
        Public pPolicyCallbackData As IntPtr
        Public pSIPClientData As IntPtr
        Public dwUIChoice As UInteger
        Public fdwRevocationChecks As UInteger
        Public dwUnionChoice As UInteger
        Public pFile As IntPtr
        Public dwStateAction As UInteger
        Public hWVTStateData As IntPtr
        Public pwszURLReference As IntPtr
        Public dwProvFlags As UInteger
        Public dwUIContext As UInteger
        Public pSignatureSettings As IntPtr
    End Structure

    <DllImport("wintrust.dll", ExactSpelling:=True, SetLastError:=False, CharSet:=CharSet.Unicode)>
    Private Function WinVerifyTrust(hwnd As IntPtr, <MarshalAs(UnmanagedType.LPStruct)> pgActionID As Guid,
                                    ByRef pWVTData As WINTRUST_DATA) As Integer
    End Function

    ''' <summary>Checks the Authenticode signature of <paramref name="strFile"/> (no window is shown).</summary>
    Public Function CheckAuthenticode(strFile As String) As SignatureCheck
        Dim fileInfo As New WINTRUST_FILE_INFO()
        fileInfo.cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_FILE_INFO)))
        fileInfo.pcwszFilePath = strFile

        Dim pFile As IntPtr = Marshal.AllocHGlobal(Marshal.SizeOf(GetType(WINTRUST_FILE_INFO)))
        Try
            Marshal.StructureToPtr(fileInfo, pFile, False)

            Dim data As New WINTRUST_DATA()
            data.cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_DATA)))
            data.dwUIChoice = WTD_UI_NONE
            data.fdwRevocationChecks = WTD_REVOKE_WHOLECHAIN
            data.dwUnionChoice = WTD_CHOICE_FILE
            data.pFile = pFile
            data.dwStateAction = WTD_STATEACTION_VERIFY
            data.dwProvFlags = WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT

            Dim intResult As Integer = WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, data)

            ' release the state kept by the check
            data.dwStateAction = WTD_STATEACTION_CLOSE
            WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, data)

            Select Case intResult
                Case 0
                    Return SignatureCheck.Valid
                Case TRUST_E_NOSIGNATURE, TRUST_E_SUBJECT_FORM_UNKNOWN, TRUST_E_PROVIDER_UNKNOWN
                    Return SignatureCheck.NotSigned
                Case Else
                    Return SignatureCheck.Invalid
            End Select
        Catch
            Return SignatureCheck.Invalid
        Finally
            Marshal.DestroyStructure(pFile, GetType(WINTRUST_FILE_INFO))
            Marshal.FreeHGlobal(pFile)
        End Try
    End Function

End Module
