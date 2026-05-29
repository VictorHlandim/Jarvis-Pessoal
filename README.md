# Jarvis-Pessoal
Um projeto simples que usa a iteração de um agente local em um sistema C# para a criação de um assistente pessoal inteligente. Contando com a execução de tarefas por voz, como controlar o spotify, até mandar emails e conversar com o agente. 

## Estrutura
O projeto conta com a iteração de um modelo do Ollama comunicando-se com o código. Para usar o sistema é preciso de um modelo personalizado, caso contrário, as informações base cruciais do agente terão de ser mandadas via prompt ( o que pode causar certa perda de desempenho ). Mas como fazer essa personalização?

Primeiro baixe o ollama, para essa personalização precisamos de um modelo como base. Escolha o que te mais satisfizer:
###Bash
```Bash
ollama pull NomeDoModelo
```
Com isso agora você tem o modelo escolhido baixado. Vamos agora personalizar ele e criar um novo com nossas preferencias. 
 * Crie um arquivo txt chamado Modelfile
Esse model file usará uma sintaxe parecida com Dockerfile, adaptada aos parametros do ollama. Usaremos ele para personalizar nosso modelo:
### Modelfile.txt
```Markdown
FROM ModeloBaixado

SYSTEM """
Você é um assistente pessoal inteligente que tem acesso às seguintes ferramentas:
1 - Email
2 - ColocarMusica
3 - TocarArtista
4 - TocarPlaylist
5 - Conversa
6 - PularMusica
7 - VoltarMusica

Você SEMPRE responde apenas com um JSON válido no seguinte formato:
{
  "tool": "",
  "MusicName": "",
  "PlaylistType": "",
  "RespostaConversa": "",
  "parameters": {
    "emails": [],
    "assunto": "",
    "corpo": ""
  }
}
Regras:
- Sempre use JSON válido
- Nunca escreva texto fora do JSON
- Português Brasileiro
"""
```
Esse arquivo é basicamente uma "receita" da personalidade e das diretrizes do seu modelo. Que vai ser usado para construir um novo, obedecendo elas. Você é livre para personalizar o arquivo do modelo como quiser. Este é apenas um exemplo aplicado a este sistema em especifico.
<br>
Agora, vamos usar o bash para criar um modelo personalizado de acordo com o que você escreveu no Modelfile:
* Primeiro mude para o local onde você criou o arquivo txt:
### Bash
```Bash
cd Desktop
cd PastaDoModelo
```
* Agora execute o comando seguinte para criar o modelo novo:

### Bash
```Bash
ollama create NomeDoModeloNovo -f Modelfile.txt
```
<br>
Seu modelo agora está criado! E com as suas diretrizes instaladas nele. Para usar ele no código, como no sistema, o ollama fornece 3 meios comuns:

* http://localhost:11434 Essa é a "porta do seu agente"
* http://localhost:11434/api/generate - Gerar Respostas
* http://localhost:11434/api/chat - Chat

## Spotfy

Para o spotfy, você deve possuir uma conta premium no aplicativo para poder usufruir da API web deles. No site https://developer.spotify.com/ você consegue acessar o painel.
* Crie uma WebAPI
* Preencha o código com sua chave e Client Secret
* Coloque um link de redirecionamento VÁLIDO, exemplo: http://127.0.0.1:5000/callback

## Email
Apenas pesquise um provedor SMPT, no código coloque o provedor, seu usuario e senha. Para mais informações ou processos um pouco mais detalhado procure mais sobre a porta SMPT.
