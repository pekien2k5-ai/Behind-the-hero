using System.Collections.Generic;
using System.IO;
using BTH.Content.Dialogues;
using NUnit.Framework;

namespace BTH.Core.Tests
{
    public sealed class DialogueBackdropTests
    {
        [Test]
        public void EveryStoryLocation_HasItsOwnSceneryAndKeepsItsActors()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "Assets")))
                root = Directory.GetParent(root)?.FullName;
            Assert.That(root, Is.Not.Null);
            var views = new Dictionary<string, DialogueBackdrop>();
            for (int i = 1; i <= 5; i++)
            foreach (bool outro in new[] { false, true })
            {
                string stage = "stage-" + i;
                var graph = outro ? DialogueCatalog.GetOutro(stage) : DialogueCatalog.GetIntro(stage);
                foreach (var node in graph.Nodes)
                {
                    var scene = DialogueSceneCatalog.Resolve(stage, outro, node.Id);
                    var view = DialogueDirectionCatalog.Backdrop(scene);
                    Assert.That(File.Exists(Path.Combine(root, "Assets", "Resources", view.Resource + ".png")), Is.True, node.Id);
                    Assert.That(view.FocusY, Is.InRange(0f, 1f), node.Id);
                    Assert.That(scene.Actors.Length, Is.InRange(1, 3), node.Id);
                    if (views.TryGetValue(scene.Location, out var previous))
                        Assert.That(view, Is.EqualTo(previous), node.Id);
                    views[scene.Location] = view;
                }
            }
            Assert.That(views.Count, Is.EqualTo(8));
            var frames = new HashSet<string>();
            foreach (var view in views.Values) Assert.That(frames.Add(view.Resource + view.Lower), Is.True);
        }

        [TestCase("stage-1", "s1_1", "ashes", true)]
        [TestCase("stage-1", "s1_3", "ashes", false)]
        [TestCase("stage-2", "s2_1", "under", false)]
        [TestCase("stage-3", "s3_1", "under", true)]
        [TestCase("stage-4", "s4_1", "depths", false)]
        [TestCase("stage-5", "s5_story_1", "dawn", false)]
        [TestCase("stage-5", "s5_2", "depths", true)]
        public void RightSettingForEachEncounter(string stage, string node, string sheet, bool lower)
        {
            var view = DialogueDirectionCatalog.Backdrop(DialogueSceneCatalog.Resolve(stage, false, node));
            Assert.That(view.Resource, Is.EqualTo("Art/Cinematic/" + sheet));
            Assert.That(view.Lower, Is.EqualTo(lower));
        }
    }
}
