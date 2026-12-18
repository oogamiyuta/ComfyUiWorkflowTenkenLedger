
Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports ComfyUiWorkflowTenkenLedger.Core

Namespace ComfyUiWorkflowTenkenLedger.UI
    Public Class MainForm
        Inherits Form
        Protected Entries As New List(Of LedgerEntry)()
        Protected ReadOnly UndoStack As New Stack(Of String)()
        Private ReadOnly inputs As New Dictionary(Of String, Control)()
        Private grid As DataGridView
        Private summaryLabel As Label
        Private keywordBox As TextBox
        Protected InventoryModelsBox As TextBox
        Protected InventoryNodesBox As TextBox
        Private ReadOnly dataPath As String = LedgerStore.DefaultDataPath()

        Protected Overridable ReadOnly Property IsPro As Boolean
            Get
                Return False
            End Get
        End Property
        Protected Overridable Sub AddExtraButtons(flow As FlowLayoutPanel)
        End Sub

        Public Sub New()
            Text = Spec.Title & If(IsPro, "(有料版)", "(無料版)")
            Width = 1280 : Height = 860
            StartPosition = FormStartPosition.CenterScreen
            Font = New Font("Yu Gothic UI", 10)
            BuildLayout()
            Entries = LedgerStore.LoadFrom(dataPath)
            RefreshGrid()
        End Sub

        Private Sub BuildLayout()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 3}
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 330))
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 44))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 104))
            Controls.Add(root)

            summaryLabel = New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = New Font("Yu Gothic UI", 11, FontStyle.Bold)}
            root.Controls.Add(summaryLabel, 0, 0)
            root.SetColumnSpan(summaryLabel, 2)

            Dim left As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True}
            root.Controls.Add(left, 0, 1)
            Dim y = 8
            For Each f In Spec.Fields
                Dim lbl As New Label With {.Text = f.Label, .Left = 8, .Top = y, .Width = 300}
                left.Controls.Add(lbl) : y += 24
                Dim ctl As Control
                If f.Kind = "combo" Then
                    Dim cb As New ComboBox With {.Left = 8, .Top = y, .Width = 300, .DropDownStyle = ComboBoxStyle.DropDownList}
                    cb.Items.AddRange(f.Options)
                    If f.Options.Length > 0 Then cb.SelectedIndex = 0 : cb.Text = f.Options(0)
                    ctl = cb
                Else
                    ctl = New TextBox With {.Left = 8, .Top = y, .Width = 300}
                End If
                inputs(f.Key) = ctl
                left.Controls.Add(ctl) : y += 34
            Next
            If Spec.HasInventoryPanel Then
                Dim lblM As New Label With {.Text = "手持ちモデル(1行に1ファイル名)", .Left = 8, .Top = y, .Width = 300}
                left.Controls.Add(lblM) : y += 24
                InventoryModelsBox = New TextBox With {.Left = 8, .Top = y, .Width = 300, .Height = 64, .Multiline = True, .ScrollBars = ScrollBars.Vertical}
                left.Controls.Add(InventoryModelsBox) : y += 70
                Dim lblN As New Label With {.Text = "導入済みノード(1行に1種別)", .Left = 8, .Top = y, .Width = 300}
                left.Controls.Add(lblN) : y += 24
                InventoryNodesBox = New TextBox With {.Left = 8, .Top = y, .Width = 300, .Height = 64, .Multiline = True, .ScrollBars = ScrollBars.Vertical}
                left.Controls.Add(InventoryNodesBox) : y += 70
                Dim checkBtn As New Button With {.Text = "ワークフローJSONを点検して追加", .Left = 8, .Top = y, .Width = 300, .Height = 36}
                AddHandler checkBtn.Click, AddressOf OnCheckWorkflow
                left.Controls.Add(checkBtn) : y += 44
            End If

            Dim right As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
            right.RowStyles.Add(New RowStyle(SizeType.Absolute, 40))
            right.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            root.Controls.Add(right, 1, 1)
            Dim filterPanel As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
            filterPanel.Controls.Add(New Label With {.Text = "絞り込み:", .AutoSize = True, .Margin = New Padding(4, 10, 4, 4)})
            keywordBox = New TextBox With {.Width = 260}
            filterPanel.Controls.Add(keywordBox)
            Dim filterBtn As New Button With {.Text = "絞り込む", .AutoSize = True}
            AddHandler filterBtn.Click, Sub() RefreshGrid()
            filterPanel.Controls.Add(filterBtn)
            Dim clearBtn As New Button With {.Text = "解除", .AutoSize = True}
            AddHandler clearBtn.Click, Sub()
                                            keywordBox.Text = ""
                                            RefreshGrid()
                                        End Sub
            filterPanel.Controls.Add(clearBtn)
            right.Controls.Add(filterPanel, 0, 0)

            grid = New DataGridView With {.Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .MultiSelect = True, .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None}
            For Each f In Spec.Fields
                Dim colIdx = grid.Columns.Add(f.Key, f.Label)
                Select Case f.Kind
                    Case "date" : grid.Columns(colIdx).Width = 95
                    Case "number" : grid.Columns(colIdx).Width = 85
                    Case "combo" : grid.Columns(colIdx).Width = 105
                    Case Else : grid.Columns(colIdx).Width = 150
                End Select
            Next
            grid.Columns(0).Width = 170
            AddHandler grid.SelectionChanged, AddressOf OnSelectionChanged
            right.Controls.Add(grid, 0, 1)

            Dim bottom As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
            root.Controls.Add(bottom, 0, 2)
            root.SetColumnSpan(bottom, 2)
            bottom.Controls.Add(MakeButton("追加", AddressOf OnAdd))
            bottom.Controls.Add(MakeButton("選択行を更新", AddressOf OnUpdate))
            bottom.Controls.Add(MakeButton("選択行を削除", AddressOf OnDelete))
            bottom.Controls.Add(MakeButton("元に戻す", AddressOf OnUndo))
            AddExtraButtons(bottom)
            If Not IsPro Then
                Dim ad As New Label With {.AutoSize = True, .ForeColor = Color.DarkSlateBlue,
                    .Text = "広告: 有料版では フォルダ一括点検、モデルフォルダ走査で在庫を自動取得、不足集計レポート出力 が使えます(BOOTHで販売中、通信は行いません)"}
                bottom.Controls.Add(ad)
            End If
        End Sub

        Protected Function MakeButton(text As String, handler As EventHandler) As Button
            Dim b As New Button With {.Text = text, .AutoSize = True, .Height = 36, .Margin = New Padding(4)}
            AddHandler b.Click, handler
            Return b
        End Function

        Public Sub LoadDemo()
            Entries = Spec.DemoEntries()
            If InventoryModelsBox IsNot Nothing Then
                InventoryModelsBox.Text = "model-a.safetensors" & vbCrLf & "vae-a.safetensors" & vbCrLf & "model-b.safetensors" & vbCrLf & "control-pose.safetensors"
                InventoryNodesBox.Text = "CheckpointLoaderSimple" & vbCrLf & "KSampler" & vbCrLf & "VAEDecode" & vbCrLf & "UpscaleModelLoader" & vbCrLf & "ControlNetLoader"
            End If
            RefreshGrid()
        End Sub

        Protected Sub PushUndo()
            UndoStack.Push(LedgerStore.SerializeEntries(Entries))
            If UndoStack.Count > 50 Then
                Dim arr = UndoStack.ToArray()
                UndoStack.Clear()
                For i = Math.Min(49, arr.Length - 1) To 0 Step -1 : UndoStack.Push(arr(i)) : Next
            End If
        End Sub
        Protected Sub SaveAndRefresh()
            LedgerStore.SaveTo(dataPath, Entries)
            RefreshGrid()
        End Sub
        Protected Sub RefreshGrid()
            Dim shown = Logic.FilterEntries(Entries, If(keywordBox Is Nothing, "", keywordBox.Text))
            grid.Rows.Clear()
            For Each e In shown
                Dim cells As New List(Of Object)()
                For Each f In Spec.Fields : cells.Add(e.GetVal(f.Key)) : Next
                Dim idx = grid.Rows.Add(cells.ToArray())
                grid.Rows(idx).Tag = e.Id
                ColorRow(grid.Rows(idx), e)
            Next
            summaryLabel.Text = LogicExtra.Summary(Entries)
        End Sub
        Private Sub ColorRow(row As DataGridViewRow, e As LedgerEntry)
            If Spec.AppName = "BousaiBichikuLedger" Then
                Dim dt As DateTime
                If Util.TryParseDate(e.GetVal("expiry"), dt) Then
                    Dim days = CInt((dt.Date - DateTime.Today).TotalDays)
                    If days < 0 Then row.DefaultCellStyle.BackColor = Color.MistyRose
                    If days >= 0 AndAlso days <= 30 Then row.DefaultCellStyle.BackColor = Color.LightYellow
                End If
            ElseIf Spec.AppName = "ComfyUiWorkflowTenkenLedger" Then
                If e.GetVal("result") <> "不足なし" AndAlso e.GetVal("result") <> "" Then row.DefaultCellStyle.BackColor = Color.LightYellow
            ElseIf Spec.AppName = "TsumiGameLedger" Then
                If e.GetVal("status") = "未プレイ" Then row.DefaultCellStyle.BackColor = Color.LightYellow
                If e.GetVal("status") = "クリア" Then row.DefaultCellStyle.BackColor = Color.Honeydew
            End If
        End Sub
        Protected Function SelectedEntries() As List(Of LedgerEntry)
            Dim r As New List(Of LedgerEntry)()
            For Each row As DataGridViewRow In grid.SelectedRows
                Dim id = CStr(row.Tag)
                Dim found = Entries.FirstOrDefault(Function(e) e.Id = id)
                If found IsNot Nothing Then r.Add(found)
            Next
            Return r
        End Function
        Private Function ReadInputs() As LedgerEntry
            Dim e As New LedgerEntry()
            For Each f In Spec.Fields
                Dim ctl = inputs(f.Key)
                If TypeOf ctl Is ComboBox Then
                    e.SetVal(f.Key, If(DirectCast(ctl, ComboBox).SelectedItem Is Nothing, "", DirectCast(ctl, ComboBox).SelectedItem.ToString()))
                Else
                    e.SetVal(f.Key, ctl.Text.Trim())
                End If
            Next
            Return e
        End Function
        Private Sub WriteInputs(e As LedgerEntry)
            For Each f In Spec.Fields
                Dim ctl = inputs(f.Key)
                If TypeOf ctl Is ComboBox Then
                    Dim cb = DirectCast(ctl, ComboBox)
                    Dim idx = cb.Items.IndexOf(e.GetVal(f.Key))
                    cb.SelectedIndex = If(idx >= 0, idx, 0) : cb.Text = If(idx >= 0, e.GetVal(f.Key), CStr(cb.Items(0)))
                Else
                    ctl.Text = e.GetVal(f.Key)
                End If
            Next
        End Sub
        Private Sub OnSelectionChanged(sender As Object, e As EventArgs)
            Dim sel = SelectedEntries()
            If sel.Count = 1 Then WriteInputs(sel(0))
        End Sub
        Private Sub OnAdd(sender As Object, e As EventArgs)
            Dim entry = ReadInputs()
            Dim err = Logic.Validate(entry)
            If err <> "" Then MessageBox.Show(err, "入力エラー") : Return
            PushUndo() : Entries.Add(entry) : SaveAndRefresh()
        End Sub
        Private Sub OnUpdate(sender As Object, e As EventArgs)
            Dim sel = SelectedEntries()
            If sel.Count <> 1 Then MessageBox.Show("更新する行を1件だけ選択してください。") : Return
            Dim entry = ReadInputs()
            Dim err = Logic.Validate(entry)
            If err <> "" Then MessageBox.Show(err, "入力エラー") : Return
            PushUndo()
            entry.Id = sel(0).Id
            Entries(Entries.IndexOf(sel(0))) = entry
            SaveAndRefresh()
        End Sub
        Private Sub OnDelete(sender As Object, e As EventArgs)
            Dim sel = SelectedEntries()
            If sel.Count = 0 Then MessageBox.Show("削除する行を選択してください。") : Return
            Dim names = String.Join(vbCrLf, sel.Select(Function(x) "・" & x.GetVal(Spec.Fields(0).Key)))
            If MessageBox.Show("次の" & sel.Count & "件を削除しますか?(元に戻すで復元できます)" & vbCrLf & names, "削除の確認", MessageBoxButtons.YesNo) <> DialogResult.Yes Then Return
            PushUndo()
            For Each s In sel : Entries.Remove(s) : Next
            SaveAndRefresh()
        End Sub
        Private Sub OnUndo(sender As Object, e As EventArgs)
            If UndoStack.Count = 0 Then MessageBox.Show("元に戻せる操作がありません。") : Return
            Entries = LedgerStore.DeserializeEntries(UndoStack.Pop())
            SaveAndRefresh()
        End Sub
        Private Sub OnCheckWorkflow(sender As Object, e As EventArgs)
            Using dlg As New OpenFileDialog With {.Filter = "ワークフローJSON (*.json)|*.json|すべてのファイル (*.*)|*.*"}
                If dlg.ShowDialog() <> DialogResult.OK Then Return
                Try
                    Dim json = File.ReadAllText(dlg.FileName)
                    Dim check = LogicExtra.ParseWorkflow(json)
                    Dim availM = InventoryModelsBox.Text.Split({vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
                    Dim availN = InventoryNodesBox.Text.Split({vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
                    LogicExtra.CheckAgainst(check, availM, availN)
                    Dim entry As New LedgerEntry()
                    entry.SetVal("workflow", Path.GetFileNameWithoutExtension(dlg.FileName))
                    entry.SetVal("result", check.Result)
                    entry.SetVal("models", String.Join(";", check.Models))
                    entry.SetVal("nodes", String.Join(";", check.Nodes))
                    entry.SetVal("missingModels", String.Join(";", check.MissingModels))
                    entry.SetVal("missingNodes", String.Join(";", check.MissingNodes))
                    entry.SetVal("checkedDate", DateTime.Today.ToString("yyyy-MM-dd"))
                    entry.SetVal("memo", "")
                    Dim preview = "判定: " & check.Result & vbCrLf & "必要モデル" & check.Models.Count & "件 / 必要ノード" & check.Nodes.Count & "件" & vbCrLf &
                        "不足モデル: " & String.Join(", ", check.MissingModels) & vbCrLf & "不足ノード: " & String.Join(", ", check.MissingNodes) & vbCrLf & "台帳へ追加しますか?"
                    If MessageBox.Show(preview, "点検結果プレビュー", MessageBoxButtons.YesNo) <> DialogResult.Yes Then Return
                    PushUndo() : Entries.Add(entry) : SaveAndRefresh()
                Catch ex As Exception
                    MessageBox.Show("JSONの読み取りに失敗しました: " & ex.Message, "エラー")
                End Try
            End Using
        End Sub
    End Class
End Namespace
