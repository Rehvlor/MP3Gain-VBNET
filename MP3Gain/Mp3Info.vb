'
'  Mp3Info.vb - MP3GainGUI class to store MP3 Replay Gain information
'
'  Copyright (C) 2001-2004 Glen Sawyer
'  VB.NET conversion of Mp3Info.cls
'
'  This library is free software; you can redistribute it and/or
'  modify it under the terms of the GNU Lesser General Public
'  License as published by the Free Software Foundation; either
'  version 2.1 of the License, or (at your option) any later version.
'
'  This library is distributed in the hope that it will be useful,
'  but WITHOUT ANY WARRANTY; without even the implied warranty of
'  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
'  Lesser General Public License for more details.
'
Option Explicit On

Imports System

Public Class Mp3Info

    Private mvarRadiodBGain As Double
    Private mvarAlbumdBGain As Double
    Private mvarModdB As Double
    Private mvarCurrMaxAmp As Double
    Private mvarCurrMaxGain As Integer
    Private mvarCurrMinGain As Integer

    ''' <summary>Long (real) file name. The list key is the 8.3 short name.</summary>
    Public mLongPathName As String = ""

    Private Const FIVELOG10TWO As Double = 1.50514997831991

    Public Sub New()
        ResetVals()
        mvarModdB = 0
    End Sub

    Private Shared Function Log2(x As Double) As Double
        Return Math.Log(x) / 0.693147180559945 'Log(2#)
    End Function

    Public ReadOnly Property RawAlbumdBGain As Double
        Get
            Return mvarAlbumdBGain
        End Get
    End Property

    Public ReadOnly Property RawRadiodBGain As Double
        Get
            Return mvarRadiodBGain
        End Get
    End Property

    Public Property CurrMaxAmp As Double
        Get
            Return mvarCurrMaxAmp
        End Get
        Set(value As Double)
            mvarCurrMaxAmp = value
        End Set
    End Property

    Public Property CurrMaxGain As Integer
        Get
            Return mvarCurrMaxGain
        End Get
        Set(value As Integer)
            mvarCurrMaxGain = value
        End Set
    End Property

    Public Property CurrMinGain As Integer
        Get
            Return mvarCurrMinGain
        End Get
        Set(value As Integer)
            mvarCurrMinGain = value
        End Set
    End Property

    Public Property AlbumdBGain As Double
        Get
            If mvarAlbumdBGain <> NOREALNUM Then
                Return mvarAlbumdBGain + mvarModdB
            Else
                Return mvarAlbumdBGain
            End If
        End Get
        Set(value As Double)
            mvarAlbumdBGain = value
        End Set
    End Property

    Public ReadOnly Property AlbumMp3Gain As Integer
        Get
            If mvarAlbumdBGain <> NOREALNUM Then
                Return CInt(Math.Round((mvarAlbumdBGain + mvarModdB) / FIVELOG10TWO))
            Else
                Return 0
            End If
        End Get
    End Property

    Public Property RadiodBGain As Double
        Get
            If mvarRadiodBGain <> NOREALNUM Then
                Return mvarRadiodBGain + mvarModdB
            Else
                Return mvarRadiodBGain
            End If
        End Get
        Set(value As Double)
            mvarRadiodBGain = value
        End Set
    End Property

    Public ReadOnly Property RadioMp3Gain As Integer
        Get
            If mvarRadiodBGain <> NOREALNUM Then
                Return CInt(Math.Round((mvarRadiodBGain + mvarModdB) / FIVELOG10TWO))
            Else
                Return 0
            End If
        End Get
    End Property

    Public ReadOnly Property MaxNoclipMp3Gain As Integer
        Get
            If (mvarCurrMaxAmp <> NOREALNUM) AndAlso
               (mvarCurrMaxAmp < 1000000.0) AndAlso
               (mvarCurrMaxAmp > 0) Then
                Dim dblAdjust As Double = 4.0 * Log2(32767.0 / mvarCurrMaxAmp)
                Return CInt(Math.Floor(dblAdjust))
            Else
                Return 0
            End If
        End Get
    End Property

    Public Sub AlterDb(vData As Double)
        Dim intGainChange As Integer

        If mvarRadiodBGain <> NOREALNUM Then
            mvarRadiodBGain += vData
        End If
        If mvarAlbumdBGain <> NOREALNUM Then
            mvarAlbumdBGain += vData
        End If
        intGainChange = CInt(-vData / FIVELOG10TWO)
        If mvarCurrMaxAmp <> NOREALNUM Then
            mvarCurrMaxAmp = mvarCurrMaxAmp * (2.0 ^ (intGainChange / 4.0))
        End If
        If mvarCurrMaxGain <> -1 Then
            mvarCurrMaxGain += intGainChange
        End If
        If mvarCurrMinGain <> -1 Then
            mvarCurrMinGain += intGainChange
        End If
    End Sub

    Public Property ModifydBGain As Double
        Get
            Return mvarModdB
        End Get
        Set(value As Double)
            mvarModdB = value
        End Set
    End Property

    Public Sub ResetVals()
        mvarRadiodBGain = NOREALNUM
        mvarAlbumdBGain = NOREALNUM
        mvarCurrMaxAmp = NOREALNUM
        mvarCurrMaxGain = -1
        mvarCurrMinGain = -1
    End Sub

End Class
