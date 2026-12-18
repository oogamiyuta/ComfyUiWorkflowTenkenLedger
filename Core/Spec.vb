
Imports System.Collections.Generic

Namespace ComfyUiWorkflowTenkenLedger.Core
    Public Module Spec
        Public Const AppName As String = "ComfyUiWorkflowTenkenLedger"
        Public Const Title As String = "ComfyUIワークフロー点検台帳"
        Public Const HasInventoryPanel As Boolean = True
        Public ReadOnly Fields As FieldSpec() = New FieldSpec() {
                New FieldSpec("workflow", "ワークフロー名", "text", New String() {}),
                New FieldSpec("result", "判定", "combo", New String() {"不足なし", "モデル不足", "ノード不足", "両方不足", "未点検"}),
                New FieldSpec("models", "必要モデル(;区切り)", "text", New String() {}),
                New FieldSpec("nodes", "必要ノード(;区切り)", "text", New String() {}),
                New FieldSpec("missingModels", "不足モデル", "text", New String() {}),
                New FieldSpec("missingNodes", "不足ノード", "text", New String() {}),
                New FieldSpec("checkedDate", "点検日", "date", New String() {}),
                New FieldSpec("memo", "メモ", "text", New String() {})}
        Public Function DemoEntries() As List(Of LedgerEntry)
            Dim result As New List(Of LedgerEntry)()
            Dim e As LedgerEntry
            e = New LedgerEntry() : e.SetVal("workflow", "portrait-basic") : e.SetVal("result", "不足なし") : e.SetVal("models", "model-a.safetensors;vae-a.safetensors") : e.SetVal("nodes", "CheckpointLoaderSimple;KSampler;VAEDecode") : e.SetVal("missingModels", "") : e.SetVal("missingNodes", "") : e.SetVal("checkedDate", "2026-12-10") : e.SetVal("memo", "基本構成") : result.Add(e)
            e = New LedgerEntry() : e.SetVal("workflow", "anime-upscale") : e.SetVal("result", "モデル不足") : e.SetVal("models", "model-b.safetensors;upscale-x4.pth") : e.SetVal("nodes", "CheckpointLoaderSimple;UpscaleModelLoader") : e.SetVal("missingModels", "upscale-x4.pth") : e.SetVal("missingNodes", "") : e.SetVal("checkedDate", "2026-12-11") : e.SetVal("memo", "アップスケール用が未導入") : result.Add(e)
            e = New LedgerEntry() : e.SetVal("workflow", "controlnet-pose") : e.SetVal("result", "ノード不足") : e.SetVal("models", "model-a.safetensors;control-pose.safetensors") : e.SetVal("nodes", "CheckpointLoaderSimple;ControlNetLoader;PoseEstimator") : e.SetVal("missingModels", "") : e.SetVal("missingNodes", "PoseEstimator") : e.SetVal("checkedDate", "2026-12-12") : e.SetVal("memo", "カスタムノード未導入") : result.Add(e)
            e = New LedgerEntry() : e.SetVal("workflow", "inpaint-fix") : e.SetVal("result", "両方不足") : e.SetVal("models", "model-c.safetensors;inpaint.safetensors") : e.SetVal("nodes", "CheckpointLoaderSimple;InpaintNode") : e.SetVal("missingModels", "inpaint.safetensors") : e.SetVal("missingNodes", "InpaintNode") : e.SetVal("checkedDate", "2026-12-13") : e.SetVal("memo", "配布ワークフロー") : result.Add(e)
            Return result
        End Function
    End Module
End Namespace
