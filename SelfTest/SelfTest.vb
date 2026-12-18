
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports ComfyUiWorkflowTenkenLedger.Core

Namespace ComfyUiWorkflowTenkenLedger.SelfTest
    Public Module SelfTestRunner
        Private passed As Integer
        Private failed As Integer
        Private Sub Check(name As String, condition As Boolean)
            If condition Then
                passed += 1 : Console.WriteLine("[PASS] " & name)
            Else
                failed += 1 : Console.WriteLine("[FAIL] " & name)
            End If
        End Sub
        Public Function Run() As Integer
            passed = 0 : failed = 0
            Dim demo = Spec.DemoEntries()
            Check("demo entries exist", demo.Count >= 4)
            Check("demo entries valid", demo.All(Function(e) Logic.Validate(e) = ""))
            Dim empty As New LedgerEntry()
            Check("empty entry invalid", Logic.Validate(empty) <> "")
            Dim json = LedgerStore.SerializeEntries(demo)
            Dim restored = LedgerStore.DeserializeEntries(json)
            Check("json roundtrip count", restored.Count = demo.Count)
            Check("json roundtrip value", restored(0).GetVal(Spec.Fields(0).Key) = demo(0).GetVal(Spec.Fields(0).Key))
            Dim csv = CsvUtil.ToCsv(demo)
            Dim rows = CsvUtil.ParseCsv(csv)
            Check("csv rows", rows.Count = demo.Count + 1)
            Check("csv header", rows(0)(0) = Spec.Fields(0).Label)
            Dim quoted = CsvUtil.ParseCsv("a,""b,c""" & vbLf & "1,2")
            Check("csv quoted comma", quoted(0)(1) = "b,c")
            Check("filter hit", Logic.FilterEntries(demo, demo(0).GetVal(Spec.Fields(0).Key)).Count >= 1)
            Check("filter miss", Logic.FilterEntries(demo, "存在しないキーワードxyz").Count = 0)
            Check("summary non-empty", LogicExtra.Summary(demo).Length > 5)
            Dim tmpDir = Path.Combine(Path.GetTempPath(), Spec.AppName & "-selftest-" & Guid.NewGuid().ToString("N"))
            Directory.CreateDirectory(tmpDir)
            Dim dataFile = Path.Combine(tmpDir, "ledger.json")
            LedgerStore.SaveTo(dataFile, demo)
            Check("store save/load", LedgerStore.LoadFrom(dataFile).Count = demo.Count)
            File.WriteAllText(Path.Combine(tmpDir, "report.csv"), "x")
            Check("unique path no overwrite", Util.UniquePath(Path.Combine(tmpDir, "report.csv")).EndsWith("report_2.csv"))
            Check("parse decimal", Util.ParseDecimal("12.5") = 12.5D)
            Check("split semi dedup", Util.SplitSemi("a;b;a").Count = 2)
            
            Dim apiJson = "{""1"":{""class_type"":""CheckpointLoaderSimple"",""inputs"":{""ckpt_name"":""model-a.safetensors""}},""2"":{""class_type"":""KSampler"",""inputs"":{""seed"":1}}}"
            Dim apiCheck = LogicExtra.ParseWorkflow(apiJson)
            Check("api nodes", apiCheck.Nodes.Count = 2)
            Check("api models", apiCheck.Models.Contains("model-a.safetensors"))
            Dim uiJson = "{""nodes"":[{""type"":""CheckpointLoaderSimple"",""widgets_values"":[""model-b.safetensors""]},{""type"":""VAEDecode"",""widgets_values"":[]}]}"
            Dim uiCheck = LogicExtra.ParseWorkflow(uiJson)
            Check("ui nodes", uiCheck.Nodes.Count = 2)
            Check("ui models", uiCheck.Models.Contains("model-b.safetensors"))
            LogicExtra.CheckAgainst(apiCheck, {"model-a.safetensors"}, {"CheckpointLoaderSimple"})
            Check("missing node detected", apiCheck.MissingNodes.Contains("KSampler"))
            Check("result node missing", apiCheck.Result = "ノード不足")
            Dim okCheck = LogicExtra.ParseWorkflow(apiJson)
            LogicExtra.CheckAgainst(okCheck, {"sub/model-a.safetensors"}, {"CheckpointLoaderSimple", "KSampler"})
            Check("result ok basename match", okCheck.Result = "不足なし")
            Check("model ext", LogicExtra.IsModelFile("x/y.safetensors") AndAlso Not LogicExtra.IsModelFile("readme.txt"))

            Console.WriteLine("SELFTEST " & passed & "/" & (passed + failed) & " passed")
            Return If(failed = 0, 0, 1)
        End Function
    End Module
End Namespace
