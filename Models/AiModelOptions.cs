public class AiModelOptions
{
    public string ModelPath { get; set; } = "";
    public uint ContextSize { get; set; } = 4096;
    public int GpuLayerCount { get; set; } = 0;
    public int MaxTokens { get; set; } = 300;
    public float Temperature { get; set; } = 0.8f;
}
