Imports Microsoft.VisualStudio.TestTools.UnitTesting

<TestClass>
Public Class CalcTests
    <TestMethod>
    Public Sub Grid_Inputs_Become_Mm()
        Assert.AreEqual(1820D, ToMm(2D))
        Assert.AreEqual(455D, ToMm(0.5D))
        Assert.AreEqual(26390D, ToMm(29D))
        Assert.AreEqual(30D, ToMm(30D))
        Assert.AreEqual(1500D, ToMm(1500D))
    End Sub

    <TestMethod>
    Public Sub Thousands_Separator_Is_Read_As_One_Number()
        ' "1,820" used to be read as 1 and then 1 × 910 = 910 mm
        Dim mm As Decimal
        Assert.IsTrue(TryParseLength("1,820", mm))
        Assert.AreEqual(1820D, mm)
        Assert.IsTrue(TryParseLength("12,345.5", mm))
        Assert.AreEqual(12345.5D, mm)
    End Sub

    <TestMethod>
    Public Sub Full_Width_Digits_Are_Accepted()
        ' Full-width digits used to read as 0, which silently meant "go back"
        Dim v As Decimal
        Assert.IsTrue(TryParseNumber("１８２０", v))
        Assert.AreEqual(1820D, v)
        Assert.IsTrue(TryParseNumber("２．５", v))
        Assert.AreEqual(2.5D, v)
        Assert.IsTrue(TryParseNumber("１，８２０", v))
        Assert.AreEqual(1820D, v)
    End Sub

    <TestMethod>
    Public Sub Bad_Numbers_Are_Refused()
        Dim v As Decimal
        For Each s In {"", "   ", "abc", "1,5", "1,50", "12a", "3.6m", "-5", "1.2.3", ",500", "1 500", Nothing}
            Assert.IsFalse(TryParseNumber(s, v), $"'{s}' should be refused")
        Next
        Dim mm As Decimal
        Assert.IsFalse(TryParseLength("2000000", mm), "longer than LENGTH_MAX_MM")
    End Sub

    <TestMethod>
    Public Sub Zero_Is_A_Valid_Length()
        ' 0 means "go back" in the console, so it must parse
        Dim mm As Decimal
        Assert.IsTrue(TryParseLength("0", mm))
        Assert.AreEqual(0D, mm)
    End Sub

    <TestMethod>
    Public Sub Area_Count_Must_Be_A_Whole_Number_From_1()
        ' "-2" used to crash, "2.5" became 2 areas and "abc" gave an empty result
        Dim n As Integer
        Assert.IsTrue(TryParseCount("3", n))
        Assert.AreEqual(3, n)
        Assert.IsTrue(TryParseCount("１０", n))
        Assert.AreEqual(10, n)
        For Each s In {"", "0", "-1", "-2", "2.5", "abc", (AREA_COUNT_MAX + 1).ToString()}
            Assert.IsFalse(TryParseCount(s, n), $"'{s}' should be refused")
        Next
    End Sub

    <TestMethod>
    Public Sub Area_Rounds_Half_Up()
        ' Math.Round on Double rounded these halves to even: 2.2, 6.2 and 414.0
        Assert.AreEqual(2.3D, Superficies(1500D, 1500D))
        Assert.AreEqual(6.3D, Superficies(2500D, 2500D))
        Assert.AreEqual(414.1D, Superficies(ToMm(20D), ToMm(25D)))
        Assert.AreEqual(2.2D, Superficies(1500D, 1490D))   ' 2.235 -> 2.2
        Assert.AreEqual(0.8D, Superficies(ToMm(1D), ToMm(1D)))   ' 0.8281
        Assert.AreEqual(0D, Superficies(200D, 200D))   ' 0.04
    End Sub

    <TestMethod>
    Public Sub Every_Grid_And_Mm_Pair_Matches_Integer_Math()
        ' Grids in tenths (0.1 to 29.9) give whole mm (a × 91), so the exact answer can be built with integers
        For a = 1 To 299
            Dim w = a * 91L
            For hmm = 30 To 3000
                Dim tenths = (w * hmm + 50000L) \ 100000L
                Assert.AreEqual(tenths / 10D, Superficies(ToMm(a / 10D), hmm), $"{a / 10D} / {hmm}")
            Next
        Next
    End Sub

    <TestMethod>
    Public Sub Total_Is_The_Sum_Of_The_Rounded_Areas()
        ' The rule the tool has always used: the total equals the column printed above it
        Dim one = Superficies(ToMm(1D), ToMm(1.5D))   ' 1.24215 -> 1.2
        Assert.AreEqual(1.2D, one)
        Assert.AreEqual(12D, Total(Enumerable.Repeat(one, 10)))
        Assert.AreEqual(0D, Total(New Decimal() {}))
    End Sub

    <TestMethod>
    Public Sub Areas_Are_Printed_With_One_Decimal()
        ' The old format "####.#" printed ".8" and an empty string for 0
        Assert.AreEqual("0.8", FormatArea(0.8D))
        Assert.AreEqual("0.0", FormatArea(0D))
        Assert.AreEqual("12.0", FormatArea(12D))
        Assert.AreEqual("414.1", FormatArea(414.1D))
        Assert.AreEqual("1820", FormatLength(1820D))
        Assert.AreEqual("1365", FormatLength(ToMm(1.5D)))
    End Sub

    <TestMethod>
    Public Sub Area_Uses_The_Same_Rules()
        Dim a As New Area With {.W = 1820D, .H = 1000D}
        Assert.AreEqual(1.8D, a.SArea())   ' 1.82 m² -> 1.8
    End Sub
End Class
