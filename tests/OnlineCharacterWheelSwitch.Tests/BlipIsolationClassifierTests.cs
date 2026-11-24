using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class BlipIsolationClassifierTests
    {
        [TestMethod]
        public void Classifier_HidesStoryMissionsProtagonistsAndStrangersInOnlineMode()
        {
            var onlineBlips = new HashSet<int> { 500 };

            // Michael (78), Franklin (88), Trevor (79), StrangersAndFreaks (66), Safehouse (40)
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(10, 78, 2, 0, false, false), onlineBlips));
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(11, 88, 2, 0, false, false), onlineBlips));
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(12, 79, 2, 0, false, false), onlineBlips));
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(13, 66, 2, 0, false, false), onlineBlips));
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(14, 40, 2, 4, false, false), onlineBlips));
            // SP Personal Vehicle not owned by POC
            Assert.IsTrue(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(15, 225, 2, 0, false, false), onlineBlips));
        }

        [TestMethod]
        public void Classifier_PreservesPlayerWaypointKnownOnlineAndNeutralShops()
        {
            var onlineBlips = new HashSet<int> { 500, 501 };

            // Player blip & Waypoint
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(1, 6, 2, 0, true, false), onlineBlips));
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(2, 8, 2, 0, false, true), onlineBlips));

            // POC Personal Vehicle (handle 500) & Shooting Range / Customizer (handle 501)
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(500, 225, 2, 0, false, false), onlineBlips));
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(501, 73, 2, 0, false, false), onlineBlips));

            // Neutral shops: LS Customs (72), Ammu-Nation (110), Barber (71), Hospital (61)
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(20, 72, 2, 0, false, false), onlineBlips));
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(21, 110, 2, 0, false, false), onlineBlips));
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(22, 71, 2, 0, false, false), onlineBlips));
            Assert.IsFalse(BlipIsolationClassifier.ShouldHideInOnlineMode(new BlipInfo(23, 61, 2, 0, false, false), onlineBlips));
        }
    }
}
