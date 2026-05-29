using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SpotifyAPI.Web.Auth;
using SpotifyAPI.Web;
using SpotifyAPI.Web.Http;
using System.Diagnostics;
using System.Collections;

namespace SolarProject.Models
{
    public class MusicSpotController
    {

        public SpotifyClient spotify;
        public string link = "link local para redirecionamento"; // Acesse a API do spotify para usar.
        public async Task IniciarSpotfy()
        {
            
            var server = new EmbedIOAuthServer(new Uri(link), 5000); //Server de autenticação
   
            await server.Start();

            server.AuthorizationCodeReceived += async (sender, response) =>
            {
                await server.Stop();

                var token = await new OAuthClient().RequestToken(
                    new AuthorizationCodeTokenRequest(
                        "Sua chave",
                        "Seu segredo",
                        response.Code,
                        new Uri(link)
                    )
                );

                spotify = new SpotifyClient(token.AccessToken); // Cria o client com o token conseguido na autenticação.

                var devices = await spotify.Player.GetAvailableDevices(); // Verifica os dispositivos que tem o spotify aberto.

                foreach(var d in devices.Devices)
                {
                    Console.WriteLine(d.Name);
                }

                if(devices == null)
                {
                    Process.Start("Seu/local/onde/está/o/Spotify.exe"); //Inicia o spotfy se não tiver nenhum dispositivo com.
                }
            };

            var request = new LoginRequest(
                server.BaseUri,
                "Sua chave",
                LoginRequest.ResponseType.Code)
            {
                Scope = new[]
                {
                    Scopes.UserReadPlaybackState,
                    Scopes.UserModifyPlaybackState
                }
            };

            BrowserUtil.Open(request.ToUri());
        }
        public async Task PularMusica()
        {
            spotify.Player.SkipNext();
        }
        public async Task VoltarMusica()
        {
            spotify.Player.SkipPrevious();   
        }

        private async void TocarURI(string musica) //Tocar URI é usado para musicas individuais, ele salva as que consegue e escolhe a padrão.
        {
            var devices = await spotify.Player.GetAvailableDevices();
            var deviceAtivo = devices.Devices.FirstOrDefault(d => d.IsActive) ?? devices.Devices.FirstOrDefault();

            if (musica != null)
            {
                await spotify.Player.ResumePlayback(new PlayerResumePlaybackRequest
                {
                    DeviceId = deviceAtivo?.Id, 
                    Uris = new[] { musica }
                });
            }
        }
        private async void TocarContextURI(string musica) // Context uri é mais para artistas e playlists, pois possuem dentro de seu catalogo diversas musicas. Dando o "Play" no conjunto e seguindo a ordem.
        {
            var devices = await spotify.Player.GetAvailableDevices();
            var deviceAtivo = devices.Devices.FirstOrDefault(d => d.IsActive) ?? devices.Devices.FirstOrDefault();

            if (musica != null)
            {
                await spotify.Player.ResumePlayback(new PlayerResumePlaybackRequest
                {
                    DeviceId = deviceAtivo?.Id, 
                    ContextUri = musica
                });
            }
        }
        public async Task ColocarMusica(string nomeDaMusica)
        {

            var search = await spotify.Search.Item( new SearchRequest(SearchRequest.Types.Track, nomeDaMusica));
            var musica = search.Tracks.Items.FirstOrDefault()?.Uri;

            TocarURI(musica);
        }

        public async Task TocarPlaylist(string nome)
        {
            var srch = await spotify.Search.Item( new SearchRequest(SearchRequest.Types.Playlist, PlaylistMinha(nome)));
            var list = srch.Playlists.Items.FirstOrDefault()?.Uri;

            TocarContextURI(list);
            
        }

        public async Task TocarArtista()
        {
            var srch = await spotify.Search.Item( new SearchRequest(SearchRequest.Types.Artist, ArtistasMeus()));
            var autista = srch.Artists.Items.FirstOrDefault()?.Uri;

            TocarContextURI(autista);
        }
        private string PlaylistMinha(string name)
        {
            switch (name.ToLower())
            {
                case "samba":
                return "nome da playlist de samba";

                case "curtidas":
                return "nome da playlist de musicas curtidas";

                case "rock":
                return "nome da playlist de rock";

                default: return "nome da playlist padrão, caso não ache as outras.";
            }
        }

        private string ArtistasMeus()
        {
            //O metodo retorna um artista alatorio.
            // Pode ser modificado para escolher se usado com CONTEXT URI e seguir o padrão da playlist.

            var artistIndex = Random.Shared.Next(0,10);

            switch(artistIndex){
                
                case 0:
                return "Slipknot";
                case 1:
                return "TakaB";
                case 2:
                return "Seu Pereira";

                default: return "Calcinha Preta";
                
            }
        }

    }
}