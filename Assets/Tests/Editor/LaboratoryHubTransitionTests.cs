using NUnit.Framework;
using PetriDish.Presentation.UI;

namespace PetriDish.Tests.Editor
{
    public sealed class LaboratoryHubTransitionTests
    {
        private static LaboratoryHubNavigationContext Context =>
            new LaboratoryHubNavigationContext(new LaboratoryDishViewData(
                "dish-1", "Dish One", "Organism", "Medium"), 1);

        [SetUp]
        public void SetUp() => LaboratoryHubExperimentEntry.Clear();

        [TearDown]
        public void TearDown() => LaboratoryHubExperimentEntry.Clear();

        [TestCase(LaboratoryHubAction.OpenDish, LaboratoryHubAction.NewExperiment)]
        [TestCase(LaboratoryHubAction.NewExperiment, LaboratoryHubAction.OpenDish)]
        [TestCase(LaboratoryHubAction.OpenDish, LaboratoryHubAction.OpenDish)]
        [TestCase(LaboratoryHubAction.NewExperiment, LaboratoryHubAction.NewExperiment)]
        public void FirstTapWinsUntilConsumed(LaboratoryHubAction first, LaboratoryHubAction second)
        {
            int loads = 0;
            var navigator = new UnityLaboratoryHubNavigator(scene =>
            {
                Assert.That(scene, Is.EqualTo(UnityLaboratoryHubNavigator.ExperimentSceneName));
                Assert.That(LaboratoryHubExperimentEntry.HasPendingRequest, Is.True);
                loads++;
                return true;
            });

            Assert.That(navigator.Navigate(first, Context).Succeeded, Is.True);
            Assert.That(navigator.Navigate(second, Context).Succeeded, Is.False);
            Assert.That(loads, Is.EqualTo(1));
            Assert.That(LaboratoryHubExperimentEntry.TryConsume(out var request), Is.True);
            bool open = first == LaboratoryHubAction.OpenDish;
            Assert.That(request.Intent, Is.EqualTo(open
                ? ExperimentEntryIntent.OpenSelectedDish : ExperimentEntryIntent.NewExperimentSetup));
            Assert.That(request.DishId, Is.EqualTo(open ? "dish-1" : null));
            Assert.That(LaboratoryHubExperimentEntry.TryConsume(out _), Is.False);
            Assert.That(navigator.Navigate(second, Context).Succeeded, Is.True);
            Assert.That(loads, Is.EqualTo(2));
        }

        [Test]
        public void UnavailableSceneAllowsRetry()
        {
            bool available = false;
            var navigator = new UnityLaboratoryHubNavigator(scene => available);
            var result = navigator.Navigate(LaboratoryHubAction.NewExperiment, Context);
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(LaboratoryHubExperimentEntry.HasPendingRequest, Is.False);
            available = true;
            Assert.That(navigator.Navigate(LaboratoryHubAction.OpenDish, Context).Succeeded, Is.True);
            Assert.That(LaboratoryHubExperimentEntry.TryConsume(out var request), Is.True);
            Assert.That(request.DishId, Is.EqualTo("dish-1"));
        }

        [Test]
        public void LoadExceptionCannotLeaveStaleIntent()
        {
            var navigator = new UnityLaboratoryHubNavigator(scene => throw new System.InvalidOperationException());
            Assert.Throws<System.InvalidOperationException>(() =>
                navigator.Navigate(LaboratoryHubAction.OpenDish, Context));
            Assert.That(LaboratoryHubExperimentEntry.HasPendingRequest, Is.False);
        }
    }
}
