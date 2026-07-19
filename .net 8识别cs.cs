using NAudio.Wave;
using Vosk;
using System.Text;

namespace SpeakerListener;

class Program
{
    // Vosk 模型路径（需提前下载，放到程序目录下的 model 文件夹）
    private const string MODEL_PATH = @"model";
    // 采样率（Vosk 要求 16kHz）
    private const int SAMPLE_RATE = 16000;

    static void Main(string[] args)
    {
        Console.WriteLine("=== 扬声器监听 + 语音识别 (Vosk) ===");
        Console.WriteLine("正在加载语音识别模型...");

        // 初始化 Vosk 识别器
        Vosk.Vosk.SetLogLevel(0); // 关闭日志
        using var model = new Model(MODEL_PATH);
        using var recognizer = new VoskRecognizer(model, SAMPLE_RATE);
        recognizer.SetMaxAlternatives(0);
        recognizer.SetWords(false);

        Console.WriteLine("模型加载完成！开始监听扬声器...");
        Console.WriteLine("按 Ctrl+C 退出\n");

        // 创建 WASAPI 环回捕获（捕获扬声器输出）
        using var capture = new WasapiLoopbackCapture();
        capture.DataAvailable += (sender, e) =>
        {
            // 将捕获的音频数据送入 Vosk 识别器
            if (recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
            {
                // 获取识别结果（完整句子）
                string result = recognizer.Result();
                var json = System.Text.Json.JsonDocument.Parse(result);
                string text = json.RootElement.GetProperty("text").GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {text}");
                }
            }
            else
            {
                // 获取部分识别结果（实时中间结果）
                string partial = recognizer.PartialResult();
                var json = System.Text.Json.JsonDocument.Parse(partial);
                string text = json.RootElement.GetProperty("partial").GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    Console.Write($"\r>> {text}"); // 覆盖显示
                }
            }
        };

        capture.RecordingStopped += (sender, e) =>
        {
            Console.WriteLine("\n录音已停止。");
        };

        // 开始捕获
        capture.StartRecording();

        // 保持程序运行
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            capture.StopRecording();
            Console.WriteLine("\n正在退出...");
        };

        while (capture.CaptureState != CaptureState.Stopped)
        {
            Thread.Sleep(100);
        }
    }
}
// 一时兴起，随便弄着玩的