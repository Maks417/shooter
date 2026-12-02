#nullable enable
using NUnit.Framework;
using Shooter.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Tests
{
    /// <summary>ADR-134 procedural visual uplift: sky ambient probe and the edited shaders.</summary>
    public sealed class VisualUpliftTests
    {
        private static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

        [Test]
        public void SkyAmbientKeepsTheTrilightLevelAndFavoursTheSunSide()
        {
            Color zenith = new Color(.04f, .1f, .22f), horizon = new Color(.3f, .34f, .4f), ground = new Color(.05f, .04f, .025f);
            var towardSun = new Vector3(.6f, .45f, 0f).normalized;
            var sh = GeneratedSky.SkyAmbient(zenith, horizon, ground, towardSun, Color.white, .88f);
            var directions = new[] { Vector3.up, Vector3.down, new Vector3(1, 0, 0), new Vector3(-1, 0, 0) };
            var colors = new Color[directions.Length];
            sh.Evaluate(directions, colors);
            Assert.That(Luminance(colors[0]), Is.GreaterThan(Luminance(colors[1])), "Sky above is brighter than the ground bounce.");
            Assert.That(Luminance(colors[2]), Is.GreaterThan(Luminance(colors[3])), "The sun's side of the sky fills more.");
            // Mean over the sphere equals the Trilight mean it replaces (within sampling error).
            var sphere = new Vector3[256]; var lit = new Color[256];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f)), mean = 0f;
            for (int i = 0; i < sphere.Length; i++)
            {
                float y = 1f - 2f * (i + .5f) / sphere.Length, r = Mathf.Sqrt(1f - y * y);
                sphere[i] = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
            }
            sh.Evaluate(sphere, lit);
            foreach (var c in lit) mean += Luminance(c) / lit.Length;
            float target = (Luminance(zenith) * .25f + Luminance(horizon) * .5f + Luminance(ground) * .25f) * .88f;
            Assert.That(mean, Is.EqualTo(target).Within(target * .05f));
        }

        [TestCase("Shooter/AnalyticSky")]
        [TestCase("Shooter/ProceduralDecal")]
        [TestCase("Shooter/CombatParticle")]
        [TestCase("Shooter/MapSurface")]
        public void EditedShadersCompileWithoutErrors(string name)
        {
            var shader = Shader.Find(name);
            Assert.That(shader, Is.Not.Null, name);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, name + " has compile errors");
            Assert.That(shader.isSupported, Is.True, name);
        }
    }
}
