using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Speech.Synthesis;

namespace SolarProject.Models
{
    public class SolarVoice
    {
        public SpeechSynthesizer syn = new SpeechSynthesizer();

        public void Initialize()
        {
            syn = new SpeechSynthesizer();

            var vozesInstaladas = syn.GetInstalledVoices();

            var vozDesejada = vozesInstaladas.FirstOrDefault(v => v.VoiceInfo.Name.Contains("Daniel")); 

            syn.SelectVoice(vozDesejada.VoiceInfo.Name);
            syn.Rate = 2;

        }

        public async Task Speak(string sentence)
        {
            Initialize();

            syn.Speak(sentence);
        }
    }
}