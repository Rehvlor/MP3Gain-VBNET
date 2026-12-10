'
'  basHandleError.vb - Simple error log writer for MP3GainGUI
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of HandleError.bas
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
Option Explicit On

Imports System
Imports System.IO
Imports Microsoft.VisualBasic

Public Module basHandleError

    ''' <summary>
    ''' Equivalent of the VB6 HandleError routine. VB6 read Err/Erl; here the caught
    ''' exception is passed in.
    ''' </summary>
    Public Sub HandleError(errSrc As String, Optional ex As Exception = Nothing)
        Dim strErrMess As String

        strErrMess = "ERROR in " & errSrc
        If ex IsNot Nothing Then
            strErrMess &= " (" & ex.GetType().Name & ") : " & ex.Message
        End If

        Try
            MsgBox(strErrMess)
        Catch
        End Try

        Try
            Dim strErrLog As String = strAppPath & AppExeName & ".log"
            File.AppendAllText(strErrLog, Now.ToString() & vbTab & strErrMess &
                               If(ex IsNot Nothing, vbCrLf & ex.ToString(), "") & vbCrLf)
        Catch
            ' Same as "On Error Resume Next" in the original: never fail while logging.
        End Try
    End Sub

End Module
