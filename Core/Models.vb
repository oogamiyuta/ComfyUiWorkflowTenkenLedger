
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Text

Namespace ComfyUiWorkflowTenkenLedger.Core
    Public Class FieldSpec
        Public Property Key As String
        Public Property Label As String
        Public Property Kind As String
        Public Property Options As String()
        Public Sub New(k As String, label As String, kind As String, options As String())
            Me.Key = k : Me.Label = label : Me.Kind = kind : Me.Options = options
        End Sub
    End Class

    Public Class LedgerEntry
        Public Property Id As String = Guid.NewGuid().ToString("N")
        Public Property Values As New Dictionary(Of String, String)()
        Public Function GetVal(key As String) As String
            Dim v As String = ""
            If Values.TryGetValue(key, v) Then Return If(v, "")
            Return ""
        End Function
        Public Sub SetVal(key As String, value As String)
            Values(key) = If(value, "")
        End Sub
        Public Function CloneEntry() As LedgerEntry
            Dim e As New LedgerEntry With {.Id = Id}
            For Each kv In Values : e.Values(kv.Key) = kv.Value : Next
            Return e
        End Function
    End Class

    Public Module Util
        Public Function ParseDecimal(s As String) As Decimal
            Dim d As Decimal
            If Decimal.TryParse(If(s, "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, d) Then Return d
            If Decimal.TryParse(If(s, "").Trim(), d) Then Return d
            Return 0D
        End Function
        Public Function IsNumber(s As String) As Boolean
            Dim d As Decimal
            Return Decimal.TryParse(If(s, "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, d) OrElse Decimal.TryParse(If(s, "").Trim(), d)
        End Function
        Public Function TryParseDate(s As String, ByRef dt As DateTime) As Boolean
            Return DateTime.TryParseExact(If(s, "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, dt)
        End Function
        Public Function UniquePath(path As String) As String
            If Not File.Exists(path) Then Return path
            Dim dir = IO.Path.GetDirectoryName(path)
            Dim baseName = IO.Path.GetFileNameWithoutExtension(path)
            Dim ext = IO.Path.GetExtension(path)
            For i = 2 To 999
                Dim cand = IO.Path.Combine(dir, baseName & "_" & i.ToString() & ext)
                If Not File.Exists(cand) Then Return cand
            Next
            Return path
        End Function
        Public Function SplitSemi(s As String) As List(Of String)
            Dim r As New List(Of String)()
            For Each part In If(s, "").Split(";"c)
                Dim t = part.Trim()
                If t <> "" AndAlso Not r.Contains(t) Then r.Add(t)
            Next
            Return r
        End Function
    End Module

    Public Module LedgerStore
        Public Function SerializeEntries(entries As List(Of LedgerEntry)) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("[")
            For i = 0 To entries.Count - 1
                Dim e = entries(i)
                sb.Append("  {""_id"":").Append(JsonString(e.Id))
                For Each f In Spec.Fields
                    sb.Append(",").Append(JsonString(f.Key)).Append(":").Append(JsonString(e.GetVal(f.Key)))
                Next
                sb.Append("}")
                If i < entries.Count - 1 Then sb.Append(",")
                sb.AppendLine()
            Next
            sb.AppendLine("]")
            Return sb.ToString()
        End Function
        Public Function DeserializeEntries(json As String) As List(Of LedgerEntry)
            Dim result As New List(Of LedgerEntry)()
            If String.IsNullOrWhiteSpace(json) Then Return result
            Using doc = System.Text.Json.JsonDocument.Parse(json)
                If doc.RootElement.ValueKind <> System.Text.Json.JsonValueKind.Array Then Return result
                For Each el In doc.RootElement.EnumerateArray()
                    Dim e As New LedgerEntry()
                    For Each prop In el.EnumerateObject()
                        If prop.Name = "_id" Then
                            e.Id = prop.Value.GetString()
                        Else
                            e.SetVal(prop.Name, If(prop.Value.ValueKind = System.Text.Json.JsonValueKind.String, prop.Value.GetString(), prop.Value.ToString()))
                        End If
                    Next
                    result.Add(e)
                Next
            End Using
            Return result
        End Function
        Private Function JsonString(s As String) As String
            Return System.Text.Json.JsonSerializer.Serialize(If(s, ""))
        End Function
        Public Function DefaultDataPath() As String
            Return IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Spec.AppName, "ledger.json")
        End Function
        Public Function LoadFrom(path As String) As List(Of LedgerEntry)
            If Not File.Exists(path) Then Return New List(Of LedgerEntry)()
            Return DeserializeEntries(File.ReadAllText(path, Encoding.UTF8))
        End Function
        Public Sub SaveTo(path As String, entries As List(Of LedgerEntry))
            Directory.CreateDirectory(IO.Path.GetDirectoryName(path))
            Dim tmp = path & ".tmp"
            File.WriteAllText(tmp, SerializeEntries(entries), New UTF8Encoding(False))
            If File.Exists(path) Then File.Delete(path)
            File.Move(tmp, path)
        End Sub
    End Module

    Public Module CsvUtil
        Public Function EscapeCsv(s As String) As String
            Dim v = If(s, "")
            If v.Contains(",") OrElse v.Contains("""") OrElse v.Contains(vbLf) OrElse v.Contains(vbCr) Then
                Return """" & v.Replace("""", """""") & """"
            End If
            Return v
        End Function
        Public Function ToCsv(entries As List(Of LedgerEntry)) As String
            Dim sb As New StringBuilder()
            Dim headers As New List(Of String)()
            For Each f In Spec.Fields : headers.Add(EscapeCsv(f.Label)) : Next
            sb.AppendLine(String.Join(",", headers))
            For Each e In entries
                Dim cells As New List(Of String)()
                For Each f In Spec.Fields : cells.Add(EscapeCsv(e.GetVal(f.Key))) : Next
                sb.AppendLine(String.Join(",", cells))
            Next
            Return sb.ToString()
        End Function
        Public Function ParseCsv(text As String) As List(Of List(Of String))
            Dim rows As New List(Of List(Of String))()
            Dim row As New List(Of String)()
            Dim sb As New StringBuilder()
            Dim inQuotes = False
            Dim i = 0
            Dim src = If(text, "")
            While i < src.Length
                Dim c = src(i)
                If inQuotes Then
                    If c = """"c Then
                        If i + 1 < src.Length AndAlso src(i + 1) = """"c Then
                            sb.Append(""""c) : i += 2 : Continue While
                        Else
                            inQuotes = False : i += 1 : Continue While
                        End If
                    Else
                        sb.Append(c) : i += 1 : Continue While
                    End If
                Else
                    If c = """"c AndAlso sb.Length = 0 Then
                        inQuotes = True : i += 1 : Continue While
                    ElseIf c = ","c Then
                        row.Add(sb.ToString()) : sb.Clear() : i += 1 : Continue While
                    ElseIf c = vbCr OrElse c = vbLf Then
                        row.Add(sb.ToString()) : sb.Clear()
                        If row.Count > 1 OrElse row(0).Trim() <> "" Then rows.Add(row)
                        row = New List(Of String)()
                        If c = vbCr AndAlso i + 1 < src.Length AndAlso src(i + 1) = vbLf Then i += 1
                        i += 1 : Continue While
                    Else
                        sb.Append(c) : i += 1 : Continue While
                    End If
                End If
            End While
            row.Add(sb.ToString())
            If row.Count > 1 OrElse row(0).Trim() <> "" Then rows.Add(row)
            Return rows
        End Function
    End Module
End Namespace
