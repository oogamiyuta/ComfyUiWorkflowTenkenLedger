
Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Text

Namespace ComfyUiWorkflowTenkenLedger.Core
    Public Module Logic
        Public Function Validate(e As LedgerEntry) As String
            Dim firstKey = Spec.Fields(0).Key
            If e.GetVal(firstKey).Trim() = "" Then Return Spec.Fields(0).Label & "を入力してください。"
            For Each f In Spec.Fields
                Dim v = e.GetVal(f.Key).Trim()
                If v = "" Then Continue For
                If f.Kind = "number" AndAlso Not Util.IsNumber(v) Then Return f.Label & "は数値で入力してください。"
                If f.Kind = "number" AndAlso Util.ParseDecimal(v) < 0 Then Return f.Label & "は0以上で入力してください。"
                If f.Kind = "date" Then
                    Dim dt As DateTime
                    If Not Util.TryParseDate(v, dt) Then Return f.Label & "は yyyy-MM-dd 形式で入力してください。"
                End If
                If f.Kind = "combo" AndAlso f.Options.Length > 0 AndAlso Not f.Options.Contains(v) Then
                    Return f.Label & "は選択肢から選んでください。"
                End If
            Next
            Return ValidateExtra(e)
        End Function
        Public Function FilterEntries(entries As List(Of LedgerEntry), keyword As String) As List(Of LedgerEntry)
            Dim kw = If(keyword, "").Trim()
            If kw = "" Then Return New List(Of LedgerEntry)(entries)
            Return entries.Where(Function(e) Spec.Fields.Any(Function(f) e.GetVal(f.Key).IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)).ToList()
        End Function
    End Module
End Namespace
