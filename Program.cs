using SolarProject.Models;
using System.Globalization;
using System.Text;
using System.Text.Json;
using NAudio.Wave;
using Whisper.net;
using Whisper.net.LibraryLoader;
using WebRtcVadSharp;

#region Declaração de Objetos

EnviadorDeEmail Send = new EnviadorDeEmail("Seu provedor ( SMPT )", "Usuário", "Senha");
MusicSpotController spot = new MusicSpotController();
SolarVoice syn = new SolarVoice();


string WakeWord = "Solar";  // Palavra usada para ativar o sistema;
await spot.IniciarSpotfy();

#endregion

#region Declaração de Metodos de Audio

WaveFileWriter? writer = null; //Valor atribuído depois no código. 

bool isProcessing = false; // Garante que o programa não mande novas requisições e novos processos enquanto já faz um processamento.
string vadResult = ""; // Valor atribuído depois no código. VadResult --> Resultado da Detecção de Voz.

WebRtcVad vad = new WebRtcVad() // VAD - Voice Activity Detection.
{
    OperatingMode = OperatingMode.VeryAggressive 
    
    // Altera a tolerancia do VAD
    // Quanto mais agressivo, mais a tolerancia desce. Fazendo com que ruídos, sons alheios ou baixos sejam mais dificeis de detectar.
};


var fac = WhisperFactory.FromPath(@"Seu modelo Whisper."); //O modelo é o que faz a transcrição da voz para texto (STT, Speech to Text)
using var proc = fac.CreateBuilder().WithLanguage("pt").WithThreads(Environment.ProcessorCount).Build(); 

// O processo consiste em uma "comparação" com inumeros fonemas, palavras e etc... que possuem no modelo whisper que voce baixou.
// Se você baixou um modelo MultiLingua, especifique qual usar como primária para o processo ocorrer de maneira mais fluida e com menos erros.


//Aqui a gente define a capturação do audio e suas configurações.
WaveInEvent waveIn = new WaveInEvent();
waveIn.WaveFormat = new WaveFormat(16000, 1); // Quantidade de hz e canais ultilizados.
waveIn.BufferMilliseconds = 30;
bool hasSpeech = false; // Variavel booleana para verificar se há detecção de voz, com o auxílio do VAD.
bool isRecording = false; 
DateTime? lastVoice = null;

// Usamos date time para salvar temporariamente quando a voz foi dita, valor atribuido no codigo em seguida.
// Fazemos o uso dela para ter certeza de que o usuario terminou de falar, impondo uma conta simples e um "cooldown" para essa certeza.


// Processo de execução, decisão do runtime. Procura os seguintes Runtimes e caso não ache segue ao proximo;
RuntimeOptions.RuntimeLibraryOrder = new List<RuntimeLibrary>
{
    // Priorizei o CUDA, para executar o processo com a GPU. Só faça isso se você tiver o CUDA Toolkit instalado e um bom hardware.
    RuntimeLibrary.Cuda, 
    RuntimeLibrary.Cuda12,
    RuntimeLibrary.Vulkan,
    RuntimeLibrary.OpenVino,
    RuntimeLibrary.Cpu
};






#endregion



await syn.Speak("Estou pronto"); // Mensagem inicial para avisar que o programa pode escutar e processar.

#region Processamento de Audio e Execução de Tarefas

List<string> SolarMemory = new List<string>(); 
// Lista que guarda o histórico de mensagens ditas e recebidas, em um maximo de 6 ( 3 perguntas, 3 respostas ) lembraveis pelo sistema.

waveIn.DataAvailable += async (s, a) =>
{
    hasSpeech = vad.HasSpeech(a.Buffer); // Vad procura a detecção de voz com o Buffer captado.


    if(hasSpeech && !isProcessing)
    {
        lastVoice = DateTime.Now; // Atualiza o valor do DateTime declarado mais acíma.

        if(!isRecording)
        {
            //Se o programa não estiver gravando e detectou voz, começa a gravar e escrever o WAV para mandar para o Whisper.
            writer = new WaveFileWriter("audio.wav", waveIn.WaveFormat);

            isRecording = true;

            Console.WriteLine("Começou fala");
        }

        writer?.Write(a.Buffer, 0, a.BytesRecorded);
    }

    if(isRecording &&
       DateTime.Now - lastVoice.Value > TimeSpan.FromSeconds(1)) // Conta mencionada, se houver mais de 1 segundo de espaçamento ele para a gravação. ( pode paracer pouco, mas é o suficiente, aumente com moderação)
    {
        isRecording = false;

        writer?.Dispose();
        writer = null;

        Console.WriteLine("Fala terminou");

        isProcessing = true;

        using var audioFile = File.OpenRead("audio.wav"); // Salva o audio WAV gravado em uma variavel.
        
        //Para cada segmento ( cada buffer de audio ) o Whisper começa seu processo.
        //E para cada seguimento deste, salvamos na variavel de resultado do vad.
        await foreach (var segment in proc.ProcessAsync(audioFile))
        {
            vadResult += segment.Text;
            Console.WriteLine($"Texto reconhecido: {vadResult}");
        }

        Console.WriteLine("Processando ação:\n");

        if(vadResult.Contains(WakeWord, StringComparison.OrdinalIgnoreCase) == true){ // SÓ executa se vadResult, conter a WakeWord.
            
            AddMemory("Usuário", vadResult); // Método auxíliar mais abaixo para adicionar itens á lista Memória.
            string prompt = ""; 

            for(var i = 0; i < SolarMemory.Count; i++) // Adiciona a memória ao prompt, criando o contexto.
            {
                prompt += SolarMemory[i];
            }

            #region Descerialização do JSON

            OllamaClient ollama = new OllamaClient();
            string resposta = await ollama.AskAsync(prompt); //Método de requisição ao Agente.

            if(resposta == null || string.IsNullOrEmpty(resposta))
            {
                Console.WriteLine("Vazio");
            }

            //Começa a deserialização.
            OllamaModelResponse modelResponse = JsonSerializer.Deserialize<OllamaModelResponse>(resposta);
            Console.WriteLine("\nJSON deserializado com sucesso.");

            if (modelResponse == null || string.IsNullOrEmpty(modelResponse.response))
            {
                Console.WriteLine("Resposta do modelo inválida ou vazia.");
                return;
            }

            //Formatação do resposta json recebida.
            string modelJson = modelResponse.response.Trim();
            if (modelJson.StartsWith("```json") && modelJson.EndsWith("```"))
            {
                int start = modelJson.IndexOf("```json") + 7;
                int end = modelJson.LastIndexOf("```");
                if (end > start)
                {
                    modelJson = modelJson.Substring(start, end - start).Trim();
                }
            }
            File.WriteAllText(@"Seu/caminho/para/resposta.json", modelJson);
            AIResponse aiResponse = JsonSerializer.Deserialize<AIResponse>(modelJson);

            Console.WriteLine("\nExtração do JSON concluída. Iniciando processamento...");

            #endregion

            void ProcessarResposta() // Case para definir qual metodo é usado de acordo com a resposta JSON do agente local.
            {
                switch(aiResponse?.tool)
                {
                    case "Email":
                        Email();
                        break;
                    case "ColocarMusica":
                        SpotfyMusic();
                        break;
                    case "TocarArtista":
                        SpotifyArtista();
                        break;
                    case "TocarPlaylist":
                        SpotList();
                        break;
                    case "Conversa":
                        Conversar();
                        break;
                    case "PularMusica":
                        PularMusica();
                        break;
                    case "VoltarMusica":
                        VoltarMusica();
                        break;                    
                    default:
                        Conversar();
                        break;
                }
            }

            #region Processamento De Respostas
            AddMemory("Solar", aiResponse.RespostaConversa); // Adiciona a resposta do Agente as memórias.

            ProcessarResposta(); //Chama a função de processamento.


            async void Conversar()
            {
                await syn.Speak(aiResponse.RespostaConversa == null ? "Não foi possivel executar.": aiResponse.RespostaConversa);
            }
            async void PularMusica()
            {
                
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
                await spot.PularMusica();
            }
            async void VoltarMusica()
            {
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
                await spot.VoltarMusica();
            }

            async void SpotfyMusic()
            {
                string nomeDaMusica = aiResponse?.MusicName;
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
                await spot.ColocarMusica(nomeDaMusica);
            }

            async void SpotifyArtista()
            {
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
                await spot.TocarArtista();
            }
            async void SpotList()
            {
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
                await spot.TocarPlaylist(aiResponse.PlaylistType);
            }
            async void Email(){

                string assunto = aiResponse?.parameters?.assunto ?? "Assunto não encontrado";
                string corpo = aiResponse?.parameters?.corpo ?? "Corpo do email não encontrado";
                List<string> emails = aiResponse?.parameters?.emails ?? new List<string>();

                for(int i = 0; i < emails.Count; i++)
                {
                    Send.EnviarEmail(ReconhecimentoDeNome(), assunto, corpo);
                }
                await syn.Speak(aiResponse.RespostaConversa == null ? "Executando agora.": aiResponse.RespostaConversa);
            }

            #endregion

// METODOS AUXILIARES

            List<string> ReconhecimentoDeNome(){

                List<string> nomesConhecidos = new List<string>{"victor", "joao"};
                List<string> identificados = new List<string>();

                foreach(var nome in nomesConhecidos)
                {
                    if(RemoverAcentos(aiResponse?.parameters?.emails.Any(e => e.Contains(nome, StringComparison.OrdinalIgnoreCase)) == true ? nome : "") == nome)
                    {
                        switch(nome)
                        {
                            case "geralt":
                                identificados.Add("Email do Geralt de Rivia");
                                break;
                            case "triss":
                                identificados.Add("Email da Triss Merigold");
                                break;
                        }
                    }
                }

                if(identificados.Count == 0)
                {
                    Console.WriteLine("Nenhum nome reconhecido nos emails fornecidos.");
                    return aiResponse?.parameters?.emails ?? new List<string>();
                }
                else{
                    return identificados;
                }
                
                
                
            }

            static string RemoverAcentos(string texto)
            {
                string normalized = texto.Normalize(NormalizationForm.FormD);
                StringBuilder sb = new StringBuilder();

                foreach (char c in normalized)
                {
                    UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(c);

                    if (uc != UnicodeCategory.NonSpacingMark)
                    {
                        sb.Append(c);
                    }
                }

                return sb.ToString().Normalize(NormalizationForm.FormC);
            }

            void AddMemory(string sujeito,string sentença)
            {
                string Memory = sujeito + ": " + sentença + "; ";

                SolarMemory.Add(Memory);
            }

            vadResult = string.Empty;
        }
        else
        {
            vadResult = string.Empty;
        }

        isProcessing = false;
    }
};
#endregion

if(SolarMemory.Count >= 6)
{
    SolarMemory.Clear();
}
Console.Clear();

waveIn.StartRecording();  /// RESPONSAVEL PELO LOOP, Mantém o programa executando e escutando enquanto não parar manualmente.
Console.ReadLine();