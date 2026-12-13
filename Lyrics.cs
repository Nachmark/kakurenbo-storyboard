using OpenTK;
using OpenTK.Graphics;
using StorybrewCommon.Scripting;
using StorybrewCommon.Storyboarding;
using StorybrewCommon.Subtitles;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace StorybrewScripts
{
    public class Lyrics : StoryboardObjectGenerator
    {
        FontGenerator font;

        const int maxHold = 3300; // ms máximos que una línea puede quedarse en pantalla

        // Secciones donde la letra va centrada y grande
        const int BlackStart = 227005; // fondo en negro antes del último kiai

        public struct Lyric
        {
            public int Start, End;
            public string Text;
            public Lyric(int start, int end, string text)
            {
                Start = start; End = end; Text = text;
            }
        }

        public override void Generate()
        {
            font = LoadFont("sb/lyrics", new FontDescription()
            {
                FontPath = @"C:\Users\Usuario\Downloads\Noto_Serif_JP\static\NotoSerifJP-Light.ttf",
                FontSize = 72,
                Color = Color4.White,
                TrimTransparency = true,
            });

            foreach (var l in loadLrc("lyrics.lrc"))
                lyricLine(l);
        }

        // ---------- Lectura del .lrc ----------

        List<Lyric> loadLrc(string file)
        {
            var path = Path.Combine(ProjectPath, file);
            AddDependency(path); // regenera al guardar el .lrc

            var re = new Regex(@"^\[(\d+):(\d+(?:\.\d+)?)\](.*)$");
            var entries = new List<KeyValuePair<int, string>>();

            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                var m = re.Match(raw.Trim());
                if (!m.Success) continue;

                double secs = int.Parse(m.Groups[1].Value) * 60
                            + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                entries.Add(new KeyValuePair<int, string>((int)Math.Round(secs * 1000), m.Groups[3].Value.Trim()));
            }

            var result = new List<Lyric>();
            for (int i = 0; i < entries.Count; i++)
            {
                var text = entries[i].Value;
                if (text == "") continue; // marca vacía = fin de la línea anterior

                int start = entries[i].Key;
                if (start >= T.End) break;

                int nextStart = i + 1 < entries.Count ? entries[i + 1].Key : start + maxHold;
                int end = Math.Min(nextStart, start + maxHold);
                end = Math.Min(end, T.End);

                result.Add(new Lyric(start, end, text));
            }
            return result;
        }

        // ---------- Dibujo ----------

        void lyricLine(Lyric l)
        {
            bool onBlack = l.Start >= BlackStart && l.Start < T.Kiai3Start;
            bool onWhite = l.Start >= T.Kiai3End && l.Start < T.OutroStart;
            bool centred = onBlack || onWhite;

            // Las centradas no pueden pasar del final de su sección
            int end = l.End;
            if (onBlack) end = Math.Min(end, T.Kiai3Start);
            if (onWhite) end = Math.Min(end, T.OutroStart);

            var origin   = centred ? OsbOrigin.Centre : OsbOrigin.CentreLeft;
            double scale = centred ? 0.55 : 0.34;
            int maxChars = centred ? 16 : 14;
            double lineH = centred ? 46 : 28;

            var softWhite = new Color4(0.92f, 0.87f, 0.82f, 1f); // blanco roto cálido
            var color = onWhite ? Color4.Black : (centred ? Color4.White : softWhite);
            double opacity = centred ? 1 : 0.8;

            var rows = splitLine(l.Text, maxChars);

            float x = centred ? 320 : -40;
            double y = centred ? 240 - (rows.Count - 1) * lineH / 2 : 290;

            foreach (var row in rows)
            {
                lyricSprite(row, l.Start, end, new Vector2(x, (float)y), origin, scale, color, opacity);
                y += lineH;
            }
        }

        // Parte en dos si supera maxChars: en el espacio más cercano a la mitad, o por la mitad
        List<string> splitLine(string text, int maxChars)
        {
            var rows = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return rows;

            if (text.Length <= maxChars)
            {
                rows.Add(text);
                return rows;
            }

            int mid = text.Length / 2;
            int cut = -1;
            for (int d = 0; d < mid; d++)
            {
                if (mid - d > 0 && (text[mid - d] == ' ' || text[mid - d] == '　')) { cut = mid - d; break; }
                if (mid + d < text.Length && (text[mid + d] == ' ' || text[mid + d] == '　')) { cut = mid + d; break; }
            }

            if (cut > 0)
            {
                rows.Add(text.Substring(0, cut).Trim());
                rows.Add(text.Substring(cut + 1).Trim());
            }
            else
            {
                rows.Add(text.Substring(0, mid));
                rows.Add(text.Substring(mid));
            }
            return rows;
        }

        void lyricSprite(string text, int start, int end, Vector2 pos, OsbOrigin origin,
                         double scale, Color4 color, double opacity)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            var tex = font.GetTexture(text);
            if (tex.IsEmpty) return;

            int fade = Math.Min(500, (end - start) / 4);

            var s = GetLayer("lyrics").CreateSprite(tex.Path, origin, pos);
            s.Scale(start, scale);
            s.Color(start, color);
            s.MoveY(OsbEasing.OutQuad, start, start + fade, pos.Y + 6, pos.Y); // pequeña subida al entrar
            s.Fade(start, start + fade, 0, opacity);
            s.Fade(end - fade, end, opacity, 0);
        }
    }
}