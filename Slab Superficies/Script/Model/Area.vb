''' <summary>
''' One rectangular slab area, in mm.
''' </summary>
Public Class Area
    ''' <summary>
    ''' Width (mm).
    ''' </summary>
    Public Property W As Decimal

    ''' <summary>
    ''' Height (mm).
    ''' </summary>
    Public Property H As Decimal

    ''' <summary>
    ''' Calculate superficies.
    ''' </summary>
    ''' <returns>Superficies of area (m²), rounded half up to one decimal.</returns>
    Public Function SArea() As Decimal
        Return Superficies(W, H)
    End Function
End Class
