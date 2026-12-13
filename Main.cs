using OpenTK;
using OpenTK.Graphics;
using StorybrewCommon.Mapset;
using StorybrewCommon.Scripting;
using StorybrewCommon.Storyboarding;
using StorybrewCommon.Storyboarding.Util;
using StorybrewCommon.Subtitles;
using StorybrewCommon.Util;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybrewScripts
{
    public class Main : StoryboardObjectGenerator
    {

        // Pantalla de osu! (widescreen 16:9)
        const double ScreenBoundsLeft   = -107;
        const double ScreenBoundsRight  = 747;
        const double ScreenBoundsTop    = 0;
        const double ScreenBoundsBottom = 480;
        const double ScreenWidth        = 854;
        const double ScreenHeight       = 480;

        double beat; // duración de un beat en ms

        public override void Generate()
        {
            beat = Beatmap.GetTimingPointAt(T.Start).BeatDuration;

            bg();
            kiai(T.Kiai1Start, T.Kiai1End);
            kiai(T.Kiai2Start, T.Kiai2End);
            kiai(T.Kiai3Start, T.Kiai3End);
            innerFlash(T.IntroStart, T.IntroEnd);   // intro: solo inner flashes
            kiai(T.OutroStart, T.End);              // outro: lluvia + inner flashes
            solo();
            sectionFlashes();
            vignette();
            cinematicBars();
            peepo();
        }

        // ---------- Secciones ----------

        void bg()
        {
            var path = Beatmap.BackgroundPath;
            var bg = GetLayer("bg").CreateSprite(path, OsbOrigin.Centre);
            var bitmap = GetMapsetBitmap(path);

            int wiggle = 10;
            double margin = wiggle + 6;
            double scale = Math.Max((ScreenHeight + margin * 2) / bitmap.Height,
                                    (ScreenWidth  + margin * 2) / bitmap.Width);
            bg.Scale(0, scale);

            // Visibilidad del fondo
            bg.Fade(0, 0);                            // invisible al principio
            bg.Fade(T.Start, T.IntroStart, 0, 1);              // entrada
            bg.Fade(227005, 227505, 1, 0);          // 03:47:005 → a negro
            bg.Fade(229338, T.Kiai3Start, 0, 1);    // 03:49:338 → 03:49:672 vuelve
            bg.Fade(T.End, T.End + 1000, 1, 0);     // salida

            // Break en blanco y negro (03:04:338 → 03:24:338)
            var bw = GetLayer("bg").CreateSprite("sb/bg_bw.jpg", OsbOrigin.Centre);
            bw.Scale(T.SoloEnd, scale);
            bw.Fade(T.SoloEnd, T.SoloEnd, 0, 1);
            bw.Fade(T.BreakEnd, T.BreakEnd, 1, 0);

            // Meneo (los dos fondos se mueven igual)
            int rate = (int)((T.End - T.Start) / 2500);
            WiggleScreen(T.Start, T.End, rate, new Vector2(320, 240), 0, wiggle, bg, bw);

            // Golpes de zoom en los kiai
            zoomKicks(bg, scale, T.Kiai1Start, T.Kiai1End);
            zoomKicks(bg, scale, T.Kiai2Start, T.Kiai2End);
            zoomKicks(bg, scale, T.Kiai3Start, T.Kiai3End);

            // 04:27:005 → fondo blanco hasta el outro
            var white = GetLayer("bg").CreateSprite("sb/p.png");
            white.ScaleVec(T.Kiai3End, ScreenWidth, ScreenHeight);
            white.Fade(T.Kiai3End, T.Kiai3End + 500, 0, 1);
            white.Fade(T.OutroStart, 0);
        }

        void zoomKicks(OsbSprite s, double baseScale, int start, int end)
        {
            for (double t = start; t < end - 5; t += beat * 4)
                s.Scale(OsbEasing.OutCubic, t, t + beat * 2, baseScale * 1.03, baseScale);
        }

        void vignette()
        {
            var vig = GetLayer("vig").CreateSprite("sb/vig.png");
            vig.Scale(T.Start, ScreenHeight / GetMapsetBitmap("sb/vig.png").Height);
            vig.Fade(T.Start - 500, T.Start, 0, 1);
            vig.Fade(T.End, T.End + 1000, 1, 0);
        }

        void kiai(int start, int end)
        {
            Rain(60, 12, start, end);
            innerFlash(start, end);
        }

        void cinematicBars()
        {
            double desiredHeight = ScreenWidth / 20.0 * 9.0;        // formato 20:9
            double barHeight = (ScreenHeight - desiredHeight) / 2.0;

            var layer = GetLayer("CinematicBars");

            var topBar = layer.CreateSprite("sb/p.png", OsbOrigin.Centre,
                new Vector2(320, (float)(ScreenBoundsTop + barHeight / 2)));
            var bottomBar = layer.CreateSprite("sb/p.png", OsbOrigin.Centre,
                new Vector2(320, (float)(ScreenBoundsBottom - barHeight / 2)));

            foreach (var bar in new[] { topBar, bottomBar })
            {
                bar.ScaleVec(T.Start, ScreenWidth, barHeight);
                bar.Color(T.Start, Color4.Black);
                bar.Fade(T.Start - 500, T.Start, 0, 1);
                bar.Fade(T.End, T.End + 1000, 1, 0);
            }
        }

        void solo()
        {
            particleBottomToUp(GetLayer("particles"), 60, T.SoloStart, T.SoloEnd,
                               Color4.White, 8, "sb/particle.png");
        }

        void sectionFlashes()
        {
            int[] cambios = { T.IntroStart, T.IntroEnd,
                  T.Kiai1Start, T.Kiai1End,
                  T.Kiai2Start, T.SoloStart, T.SoloEnd,
                  T.BreakEnd,
                  T.Kiai3Start, T.Kiai3End,
                  T.OutroStart };

            var s = GetLayer("flash").CreateSprite("sb/p.png");
            s.ScaleVec(cambios[0], ScreenWidth, ScreenHeight);
            s.Additive(cambios[0], cambios.Last() + beat * 2);

            foreach (var t in cambios)
                s.Fade(OsbEasing.Out, t, t + beat * 2, 0.7, 0);
        }

        void peepo()
        {
            var layer = GetLayer("peepo");

            int frames = 60;                         // nº de PNG en sb/peepo/
            double frameDelay = beat * 8 / frames;   // 1 ciclo de animación = 2 beats
            double sc = 0.8;                         // 128 px * 0.8 ≈ 100 px
            double restY = 440;                      // apoyado sobre la barra de abajo

            // Notas del mapa durante el peepo (siguen los tambores)
            var hits = Beatmap.HitObjects
                .Where(h => h.StartTime >= T.PeepoStart - 5 && h.StartTime < T.PeepoEnd - 5)
                .Select(h => h.StartTime)
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            foreach (var left in new[] { true, false })
            {
                float x = left ? -50 : 690;
                var p = layer.CreateAnimation("sb/peepo/peepo.png", frames, frameDelay,
                                              OsbLoopType.LoopForever, OsbOrigin.BottomCentre,
                                              new Vector2(x, (float)restY));

                if (!left) p.FlipH(T.PeepoStart, T.PeepoEnd); // el de la derecha mira al otro lado

                p.Fade(T.PeepoStart, 1);
                p.Fade(T.PeepoEnd, 0);

                // Entrada y salida desde abajo
                p.MoveY(OsbEasing.OutBack, T.PeepoStart, T.PeepoStart + beat * 2, 480 + 110, restY);
                p.MoveY(OsbEasing.InBack, T.PeepoEnd - beat * 2, T.PeepoEnd, restY, 480 + 110);

                // Rebote en cada nota: se aplasta y vuelve
                p.ScaleVec(T.PeepoStart, sc, sc);
                for (int i = 0; i < hits.Count; i++)
                {
                    double t = hits[i];
                    double next = i + 1 < hits.Count ? hits[i + 1] : T.PeepoEnd;
                    double dur = Math.Min(beat * 0.75, next - t);
                    p.ScaleVec(OsbEasing.OutQuad, t, t + dur, sc * 1.08, sc * 0.92, sc, sc);
                }
            }
        }

        // ---------- Efectos ----------

        // Lluvia
        void Rain(int ct, double factor, int start, int end)
        {
            // ct => num de partículas, factor => largo de la gota
            for (int i = 0; i < ct; i++)
            {
                OsbSprite p = GetLayer("particles").CreateSprite("sb/p.png", OsbOrigin.Centre);
                double time = 300;
                double scale = 1000 / time * factor;
                int x = Random((int)ScreenBoundsLeft, (int)ScreenBoundsRight + 200);
                int dx = Random(-50, 0);
                p.Fade(start, start, 0, 1);
                p.Fade(end, end, 1, 0);
                p.Color(start, Color4.Gray);
                p.ScaleVec(start, 0.5, scale);
                p.StartLoopGroup(start - Random(0, time), (int)((end - start) / time) + 2);
                p.MoveX(OsbEasing.InOutSine, 0, time, x, x + dx);
                p.MoveY(0, time, 0, 480);
                p.EndGroup();
                p.Additive(start);
            }
        }

        // Inner flash cada 4 beats entre start y end
        void innerFlash(int start, int end)
        {
            var s = GetLayer("innerFlash").CreateSprite("sb/p.png");

            var times = new List<int>();
            for (double t = start; t < end - 5; t += beat * 4)
                times.Add((int)Math.Round(t));
            times.Add(end); // el último no flashea, solo marca el final

            innerFlashing(s, times.ToArray());
        }

        void innerFlashing(OsbSprite s, params int[] ints)
        {
            s.ScaleVec(ints[0], ScreenWidth, ScreenHeight);

            for (int i = 0; i < ints.Length - 1; i++)
            {
                int t = ints[i];
                int gap = ints[i + 1] - t;
                s.Fade(t, t + (gap <= 500 ? 170 : 500), 0.1, 0);
            }
        }

        // Partículas de abajo hacia arriba
        void particleBottomToUp(StoryboardLayer layer, int numOfParticles, int pStartTime, int pEndTime,
                                Color4 particleColor, int numOfLoops, string path)
        {
            double loopDuration = (double)(pEndTime - pStartTime) / numOfLoops;

            for (int i = 0; i < numOfParticles; i++)
            {
                double startX = Random(ScreenBoundsLeft, ScreenBoundsRight);
                double startY = Random(ScreenBoundsTop, ScreenBoundsBottom);
                OsbSprite p = layer.CreateSprite(path);

                p.Fade(pStartTime, 0.6);
                p.Fade(pEndTime, 0);

                double scale = (i % 10 == 0) ? Random(0.25, 0.5) : Random(0.07, 0.125);
                p.Scale(pStartTime, scale);
                p.Color(pStartTime, particleColor);
                p.Additive(pStartTime, pEndTime);

                double timeToTop    = loopDuration * (startY / ScreenHeight);
                double timeToOrigin = loopDuration - timeToTop;
                double moveX = Random(-40, 40);

                p.StartLoopGroup(pStartTime, numOfLoops);
                p.MoveY(0, timeToTop, startY, ScreenBoundsTop);
                p.MoveY(timeToTop, loopDuration, ScreenBoundsBottom, startY);
                p.MoveX(OsbEasing.InOutSine, 0, timeToTop, startX, startX + moveX);
                p.MoveX(OsbEasing.InOutSine, timeToTop, loopDuration, startX + moveX, startX);
                p.EndGroup();
            }
        }

        public void WiggleScreen(double startTime, double endTime, int rate, Vector2 InitPos, double InitRot, int wiggleAmount, params OsbSprite[] sprites)
        {
            // rate = número de cambios de posición (más alto = más meneos)
            var loopTime = (endTime - startTime) / rate;

            // Posición
            var previousCord = InitPos;
            for (int i = 0; i < rate - 1; i++)
            {
                var tempCord = new Vector2(
                    (float)Random(InitPos.X - wiggleAmount, InitPos.X + wiggleAmount),
                    (float)Random(InitPos.Y - wiggleAmount, InitPos.Y + wiggleAmount));

                foreach (var sprite in sprites)
                    sprite.Move(OsbEasing.InOutSine, startTime + loopTime * i, startTime + loopTime * (i + 1), previousCord, tempCord);

                previousCord = tempCord;
            }

            // Rotación: cambia cada 2 segmentos, a un ángulo aleatorio entre -0.01 y 0.01 rad
            double previousRotation = InitRot;
            int rotSteps = (rate - 1) / 2;
            for (int i = 0; i < rotSteps; i++)
            {
                double tempRot = Random(-0.01, 0.01);

                foreach (var sprite in sprites)
                    sprite.Rotate(OsbEasing.InOutSine, startTime + loopTime * 2 * i, startTime + loopTime * 2 * (i + 1), previousRotation, tempRot);

                previousRotation = tempRot;
            }

            // Vuelta a la posición y rotación iniciales
            double rotEnd = startTime + loopTime * 2 * rotSteps;
            foreach (var sprite in sprites)
            {
                sprite.Rotate(OsbEasing.InOutSine, rotEnd, endTime, previousRotation, InitRot);
                sprite.Move(OsbEasing.InOutSine, startTime + loopTime * (rate - 1), endTime, previousCord, InitPos);
            }
        }
    }
}