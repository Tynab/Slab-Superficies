Imports System.Globalization
Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>
''' Slab area calculations and input parsing. No console, no WinForms and no settings here,
''' so the unit tests can compile this file on its own.
''' All lengths are in mm and all arithmetic is Decimal, so results never depend on binary rounding noise.
''' </summary>
Public Module Calc
    ''' <summary>
    ''' One grid (3 shaku) in mm. Inputs below GRID_LIMIT are read as a number of grids.
    ''' </summary>
    Public Const GRID_MM As Decimal = 910D

    ''' <summary>
    ''' Inputs below this value are grid counts; this value and above are mm.
    ''' </summary>
    Public Const GRID_LIMIT As Decimal = 30D

    ''' <summary>
    ''' Largest number of areas the tool accepts.
    ''' </summary>
    Public Const AREA_COUNT_MAX As Integer = 100

    ''' <summary>
    ''' Largest length the tool accepts (mm).
    ''' </summary>
    Public Const LENGTH_MAX_MM As Decimal = 1000000D

    ''' <summary>
    ''' Thousands separators must group exactly three digits, so "1,500" is 1500 and "1,5" is refused.
    ''' </summary>
    Private ReadOnly RX_GROUPED As New Regex("^\d{1,3}(,\d{3})+(\.\d+)?$", RegexOptions.CultureInvariant)

    ''' <summary>
    ''' Plain number with an optional decimal part.
    ''' </summary>
    Private ReadOnly RX_PLAIN As New Regex("^\d+(\.\d+)?$", RegexOptions.CultureInvariant)

    ''' <summary>
    ''' Convert an input to mm: below GRID_LIMIT it is a number of grids (× 910 mm), otherwise mm.
    ''' </summary>
    ''' <param name="value">Input value.</param>
    ''' <returns>Length in mm.</returns>
    Public Function ToMm(value As Decimal) As Decimal
        Return If(value < GRID_LIMIT, value * GRID_MM, value)
    End Function

    ''' <summary>
    ''' Area in m², rounded half up (四捨五入) to one decimal: 2.25 → 2.3, 2.24 → 2.2.
    ''' </summary>
    ''' <param name="w">Width (mm).</param>
    ''' <param name="h">Height (mm).</param>
    Public Function Superficies(w As Decimal, h As Decimal) As Decimal
        Return Math.Round(w * h / 1000000D, 1, MidpointRounding.AwayFromZero)
    End Function

    ''' <summary>
    ''' Total area: the sum of the rounded areas, so the total always equals the column above it.
    ''' This is the rule the tool has always used.
    ''' </summary>
    ''' <param name="areas">Rounded areas (m²).</param>
    Public Function Total(areas As IEnumerable(Of Decimal)) As Decimal
        Dim sum = 0D
        For Each s In areas
            sum += s
        Next
        Return sum
    End Function

    ''' <summary>
    ''' Format an area with exactly one decimal and a leading zero: 0.8 → "0.8", 0 → "0.0", 12 → "12.0".
    ''' </summary>
    ''' <param name="value">Area (m²).</param>
    Public Function FormatArea(value As Decimal) As String
        Return value.ToString("0.0", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Format a length with at most one decimal.
    ''' </summary>
    ''' <param name="value">Length (mm).</param>
    Public Function FormatLength(value As Decimal) As String
        Return value.ToString("0.#", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Turn full-width digits and signs (typed with a Japanese IME) into ASCII, and trim spaces.
    ''' </summary>
    ''' <param name="text">Raw input.</param>
    ''' <returns>Normalized text, never Nothing.</returns>
    Public Function NormalizeInput(text As String) As String
        If text Is Nothing Then
            Return String.Empty
        End If
        Dim sb As New StringBuilder(text.Length)
        For Each c In text
            Select Case c
                Case "０"c To "９"c
                    sb.Append(ChrW(AscW("0"c) + (AscW(c) - AscW("０"c))))
                Case "．"c
                    sb.Append("."c)
                Case "，"c
                    sb.Append(","c)
                Case "－"c, "−"c
                    sb.Append("-"c)
                Case "　"c
                    sb.Append(" "c)
                Case Else
                    sb.Append(c)
            End Select
        Next
        Return sb.ToString().Trim()
    End Function

    ''' <summary>
    ''' Read a non-negative number such as 1500, 1,500, 1500.5, 2.5 or full-width １５００.
    ''' Anything else (letters, empty text, "1,5", negative numbers) is refused.
    ''' </summary>
    ''' <param name="text">Raw input.</param>
    ''' <param name="value">Parsed value.</param>
    ''' <returns>True when the text is a valid number.</returns>
    Public Function TryParseNumber(text As String, ByRef value As Decimal) As Boolean
        value = 0D
        Dim s = NormalizeInput(text)
        If Not RX_PLAIN.IsMatch(s) AndAlso Not RX_GROUPED.IsMatch(s) Then
            Return False
        End If
        Return Decimal.TryParse(s.Replace(",", String.Empty), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, value)
    End Function

    ''' <summary>
    ''' Read a length typed by the user and convert it to mm.
    ''' </summary>
    ''' <param name="text">Raw input.</param>
    ''' <param name="mm">Length in mm; 0 when the user typed 0.</param>
    ''' <returns>True when the text is a valid length (0 included) within LENGTH_MAX_MM.</returns>
    Public Function TryParseLength(text As String, ByRef mm As Decimal) As Boolean
        mm = 0D
        Dim v As Decimal
        If Not TryParseNumber(text, v) Then
            Return False
        End If
        mm = ToMm(v)
        Return mm <= LENGTH_MAX_MM
    End Function

    ''' <summary>
    ''' Read the number of areas: a whole number from 1 to AREA_COUNT_MAX.
    ''' </summary>
    ''' <param name="text">Raw input.</param>
    ''' <param name="count">Parsed count.</param>
    ''' <returns>True when valid.</returns>
    Public Function TryParseCount(text As String, ByRef count As Integer) As Boolean
        count = 0
        Dim s = NormalizeInput(text)
        Return Integer.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, count) AndAlso count >= 1 AndAlso count <= AREA_COUNT_MAX
    End Function
End Module
