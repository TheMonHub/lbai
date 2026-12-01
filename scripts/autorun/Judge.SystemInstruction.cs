using System;
using System.Reflection;

namespace livebyai.scripts
{
    public partial class Judge
    {
        // Using AI to write for another AI
        // Crazy right?
        private static readonly string SystemInstruction = EmbedHelper.ReadEmbeddedResource("livebyai.ai_instruction.main.txt");
    }
}