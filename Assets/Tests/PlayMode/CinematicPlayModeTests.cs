using System.Collections.Generic;
using BTH.Content.Dialogues;
using BTH.Content.Units;
using BTH.Game;
using NUnit.Framework;

namespace BTH.PlayMode.Tests
{
    public sealed class CinematicPlayModeTests
    {
        private CutsceneController _scene;
        [SetUp] public void SetUp() => _scene = new CutsceneController();
        [TearDown] public void TearDown() => _scene.Dispose();

        [Test]
        public void EveryStageLoadsItsBackdropAndAnimatedCharacters()
        {
            for (int i = 1; i <= 5; i++)
            foreach (bool outro in new[] { false, true })
            {
                string stage = "stage-" + i;
                var graph = outro ? DialogueCatalog.GetOutro(stage) : DialogueCatalog.GetIntro(stage);
                _scene.Begin(stage, outro, graph.Get(graph.StartId), null, null);
                foreach (var node in graph.Nodes)
                {
                    _scene.ShowNode(node, null, null);
                    var view = DialogueDirectionCatalog.Backdrop(_scene.Scene);
                    Assert.That(_scene.Backdrop, Is.Not.Null, node.Id);
                    Assert.That("Art/Cinematic/" + _scene.Backdrop.name, Is.EqualTo(view.Resource), node.Id);
                    foreach (var actor in _scene.Scene.Actors)
                        Assert.That(ArtCatalog.GetUnitAnimFrames(actor.UnitId, UnitAnimState.Idle), Is.Not.Empty, node.Id);
                }
            }
        }

        [Test]
        public void MorbidaFacingWanderer_EnterThenIdleAndKeepPositionsWhenSpeakerChanges()
        {
            var graph = DialogueCatalog.GetIntro("stage-2");
            var witch = graph.Get("s2_1");
            var reply = graph.Get("s2_2");
            _scene.Begin("stage-2", false, witch, null, null);
            var background = _scene.Backdrop;
            Assert.That(_scene.LeftActorId, Is.EqualTo(UnitCatalog.WandererId));
            Assert.That(_scene.RightActorId, Is.EqualTo(UnitCatalog.PlagueWitchId));
            Assert.That(_scene.Scene.Actors[1].FacingLeft, Is.True);
            _scene.Tick(.1f, witch, null, null);
            Assert.That(_scene.LeftAnimState, Is.EqualTo(UnitAnimState.Walk));
            for (int i = 0; i < 6; i++) _scene.Tick(.1f, witch, null, null);
            _scene.CompleteCurrentLine(witch);
            Assert.That(_scene.GetVisibleText(witch), Is.EqualTo(witch.Text));
            _scene.Tick(.1f, reply, null, null);
            Assert.That(_scene.Backdrop, Is.SameAs(background));
            Assert.That(_scene.LeftAnimState, Is.EqualTo(UnitAnimState.Idle));
            Assert.That(_scene.RightAnimState, Is.EqualTo(UnitAnimState.Idle));
        }

        [Test]
        public void MalkorFall_HasThreeActorsAndOnlyPlaysEffectOnce()
        {
            var node = DialogueCatalog.GetOutro("stage-4").Get("s4_story_end_1");
            var sounds = new List<string>();
            int shakes = 0;
            _scene.Begin("stage-4", true, node, sounds.Add, (a,b) => shakes++);
            for (int i = 0; i < 10; i++) _scene.Tick(.1f, node, sounds.Add, (a,b) => shakes++);
            Assert.That(_scene.Scene.Actors.Length, Is.EqualTo(3));
            Assert.That(_scene.RightAnimState, Is.EqualTo(UnitAnimState.Death));
            CollectionAssert.AreEqual(new[] { "attack3" }, sounds);
            Assert.That(shakes, Is.EqualTo(1));
        }
    }
}
