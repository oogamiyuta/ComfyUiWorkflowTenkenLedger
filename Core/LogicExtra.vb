
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq

Namespace ComfyUiWorkflowTenkenLedger.Core
    Public Class WorkflowCheck
        Public Property Models As New List(Of String)()
        Public Property Nodes As New List(Of String)()
        Public Property MissingModels As New List(Of String)()
        Public Property MissingNodes As New List(Of String)()
        Public ReadOnly Property Result As String
            Get
                If MissingModels.Count > 0 AndAlso MissingNodes.Count > 0 Then Return "両方不足"
                If MissingModels.Count > 0 Then Return "モデル不足"
                If MissingNodes.Count > 0 Then Return "ノード不足"
                Return "不足なし"
            End Get
        End Property
    End Class

    Public Module LogicExtra
        Private ReadOnly ModelExts As String() = {".safetensors", ".ckpt", ".pt", ".pth", ".bin", ".onnx", ".gguf", ".sft"}
        Public Function ValidateExtra(e As LedgerEntry) As String
            Return ""
        End Function
        Public Function IsModelFile(s As String) As Boolean
            Dim lower = If(s, "").Trim().ToLowerInvariant()
            Return ModelExts.Any(Function(ext) lower.EndsWith(ext))
        End Function
        Private Sub AddUnique(list As List(Of String), value As String)
            Dim v = If(value, "").Trim()
            If v <> "" AndAlso Not list.Any(Function(x) String.Equals(x, v, StringComparison.OrdinalIgnoreCase)) Then list.Add(v)
        End Sub
        Private Sub CollectStrings(el As System.Text.Json.JsonElement, models As List(Of String))
            Select Case el.ValueKind
                Case System.Text.Json.JsonValueKind.String
                    Dim s = el.GetString()
                    If IsModelFile(s) Then AddUnique(models, Path.GetFileName(s.Replace("/"c, "\"c)))
                Case System.Text.Json.JsonValueKind.Array
                    For Each item In el.EnumerateArray() : CollectStrings(item, models) : Next
                Case System.Text.Json.JsonValueKind.Object
                    For Each prop In el.EnumerateObject() : CollectStrings(prop.Value, models) : Next
            End Select
        End Sub
        Public Function ParseWorkflow(json As String) As WorkflowCheck
            Dim check As New WorkflowCheck()
            Using doc = System.Text.Json.JsonDocument.Parse(json)
                Dim root = doc.RootElement
                If root.ValueKind <> System.Text.Json.JsonValueKind.Object Then Return check
                Dim nodesEl As System.Text.Json.JsonElement
                If root.TryGetProperty("nodes", nodesEl) AndAlso nodesEl.ValueKind = System.Text.Json.JsonValueKind.Array Then
                    For Each node In nodesEl.EnumerateArray()
                        Dim typeEl As System.Text.Json.JsonElement
                        If node.ValueKind = System.Text.Json.JsonValueKind.Object AndAlso node.TryGetProperty("type", typeEl) AndAlso typeEl.ValueKind = System.Text.Json.JsonValueKind.String Then
                            AddUnique(check.Nodes, typeEl.GetString())
                        End If
                        CollectStrings(node, check.Models)
                    Next
                Else
                    For Each prop In root.EnumerateObject()
                        If prop.Value.ValueKind = System.Text.Json.JsonValueKind.Object Then
                            Dim ct As System.Text.Json.JsonElement
                            If prop.Value.TryGetProperty("class_type", ct) AndAlso ct.ValueKind = System.Text.Json.JsonValueKind.String Then
                                AddUnique(check.Nodes, ct.GetString())
                            End If
                        End If
                        CollectStrings(prop.Value, check.Models)
                    Next
                End If
            End Using
            check.Models.Sort() : check.Nodes.Sort()
            Return check
        End Function
        Public Function CheckAgainst(check As WorkflowCheck, availableModels As IEnumerable(Of String), availableNodes As IEnumerable(Of String)) As WorkflowCheck
            Dim availM = New HashSet(Of String)(availableModels.Select(Function(s) Path.GetFileName(If(s, "").Trim().Replace("/"c, "\"c))), StringComparer.OrdinalIgnoreCase)
            Dim availN = New HashSet(Of String)(availableNodes.Select(Function(s) If(s, "").Trim()), StringComparer.OrdinalIgnoreCase)
            check.MissingModels = check.Models.Where(Function(m) Not availM.Contains(Path.GetFileName(m))).ToList()
            check.MissingNodes = check.Nodes.Where(Function(n) Not availN.Contains(n)).ToList()
            Return check
        End Function
        Public Function Summary(entries As List(Of LedgerEntry)) As String
            Dim ok = entries.Where(Function(e) e.GetVal("result") = "不足なし").Count()
            Dim ng = entries.Count - ok
            Return "点検済み" & entries.Count & "件 / 不足なし" & ok & "件 / 不足あり・未点検" & ng & "件"
        End Function
    End Module
End Namespace
