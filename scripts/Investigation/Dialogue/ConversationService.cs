using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Story;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dot_battle_signal_bus.scripts.Investigation.Services
{
    public class ConversationService
    {

        private WitnessEncounter _currentWitness;
        private int _defaultResponseIndex;

        public void BeginConversation(
            WitnessData data,
            WitnessState state)
        {
            _currentWitness = new WitnessEncounter
            {
                Data = data,
                State = state
            };
            _defaultResponseIndex = 0;
        }
        public void Initialize()
        {
            //responses depends on mood?
            //catch response from TopicAsked signal, then emit a response signal with the line to display
            SignalBus.Instance.TopicAsked += GetResponseForTopic;
        }

        public void GetResponseForTopic(string topic)
        {
            string response = string.Empty;
            ClueEntry clue = _currentWitness.Data.KnownClues.FirstOrDefault(x => x.Topics.Contains(topic));

            if (clue != null)
            {
                response = clue.DisplayText;
            }
            else
            {
                var defaults = _currentWitness.Data.DefaultResponse;

                response = defaults.Length > 0
                    ? defaults[_defaultResponseIndex++ % defaults.Length]
                    : $"I don't know about {topic}.";
            }   

            SignalBus.Instance.EmitSignal(SignalBus.SignalName.DialogueLineShown,response);

        }
    }
}