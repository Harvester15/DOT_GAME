using dot_battle_signal_bus.scripts.Investigation;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dot_battle_signal_bus.scripts.UI.story
{
    public partial class Witnesses : Control
    {

        public override void _Ready()
        {
            Visible = false;
            SignalBus.Instance.DisplayWitness += ShowWitness;
            SignalBus.Instance.WitnessesToggled += Toggle;
        }

        private void ShowWitness(WitnessData witnessData)
        {
            GD.Print("ShowWitness from Witnesses");
            Toggle();
        }

        public override void _ExitTree()
        {
            SignalBus.Instance.DisplayWitness -= ShowWitness;
            SignalBus.Instance.WitnessesToggled -= Toggle;
        }
        public void Toggle()
        {
            Visible = !Visible;
        }
    }
}
