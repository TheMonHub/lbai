// SPDX-License-Identifier: Apache-2.0
// Copyright (c) 2026 TheMonHub

using System;
using System.Reflection;

namespace livebyai.scripts.non_godot
{
    public static class EmbedHelper
    {
        public static string ReadEmbeddedResource(string name)
        {
            using (var stream = Assembly.GetExecutingAssembly()
                       .GetManifestResourceStream(name))
            using (var reader = new System.IO.StreamReader(stream ?? throw new InvalidOperationException()))
            {
                return reader.ReadToEnd();
            }
        }
    }
}