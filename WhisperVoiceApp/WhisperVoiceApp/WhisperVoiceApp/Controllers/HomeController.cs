using Microsoft.AspNetCore.Mvc;
using NAudio.Lame;
using NAudio.Wave;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace WhisperMvcApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public HomeController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Transcribe(IFormFile audio_file)
        {
            if (audio_file == null || audio_file.Length == 0)
                return BadRequest("No audio file received");

            try
            {
                // 1. Read incoming audio (webm, wav, whatever the browser sends)
                await using var inputStream = audio_file.OpenReadStream();

                // 2. Convert to MP3 in memory
                await using var mp3Stream = new MemoryStream();

                using var reader = new StreamMediaFoundationReader(inputStream);

                var targetFormat = new WaveFormat(16000, 1); // 16 kHz mono – best for Whisper
                using var resampler = new MediaFoundationResampler(reader, targetFormat)
                {
                    ResamplerQuality = 60
                };

                using var mp3Writer = new LameMP3FileWriter(mp3Stream, targetFormat, 128); // 128 kbps

                const int bufferSize = 8192;
                var buffer = new byte[bufferSize];
                int bytesRead;

                while ((bytesRead = resampler.Read(buffer, 0, bufferSize)) > 0)
                {
                    mp3Writer.Write(buffer, 0, bytesRead);
                }

                mp3Writer.Flush();
                mp3Stream.Position = 0;

                // Safety check: did we actually convert something?
                if (mp3Stream.Length == 0)
                {
                    Console.WriteLine("Warning: MP3 conversion produced empty file");
                    return BadRequest("Audio conversion failed – empty output");
                }

                // 3. Log what we are really sending
                Console.WriteLine("Sending MP3 to Whisper:");
                Console.WriteLine("URL: asr?task=transcribe&output=txt&language=en");
                Console.WriteLine("File name: recording.mp3");
                Console.WriteLine("Content-Type: audio/mpeg");
                Console.WriteLine($"MP3 size: {mp3Stream.Length} bytes");

                // 4. Forward to container
                var client = _httpClientFactory.CreateClient();
                client.BaseAddress = new Uri("http://localhost:9000/");

                using var formContent = new MultipartFormDataContent();

                var mp3Content = new StreamContent(mp3Stream);
                mp3Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/mpeg");

                formContent.Add(mp3Content, "audio_file", "recording.mp3");

                var response = await client.PostAsync(
                    "asr?task=transcribe&output=txt&language=en",
                    formContent);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Whisper failed ({response.StatusCode}): {error}");
                    return StatusCode((int)response.StatusCode, error);
                }

                var transcription = await response.Content.ReadAsStringAsync();
                transcription = transcription?.Trim() ?? string.Empty;

                Console.WriteLine($"Transcription result: '{transcription}' (length: {transcription.Length})");

                return Ok(new { text = transcription });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during conversion/transcription: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                return StatusCode(500, "Failed to process audio");
            }
        }
    }
}