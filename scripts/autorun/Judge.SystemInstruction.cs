using livebyai.scripts.non_godot;

namespace livebyai.scripts.autorun
{
    public abstract partial class Judge
    {
        // Using AI to write for another AI
        // Crazy right?
        private static readonly string SystemInstruction = EmbedHelper.ReadEmbeddedResource("livebyai.ai_instruction.main.txt");
    }
}