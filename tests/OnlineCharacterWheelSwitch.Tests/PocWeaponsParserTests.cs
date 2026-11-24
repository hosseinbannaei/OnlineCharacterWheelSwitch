using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class PocWeaponsParserTests
    {
        [TestMethod]
        public void Parse_ExtractsOwnedWeaponsAmmoTintAndEnabledComponents()
        {
            const string sample = @"
[MINIGUN]
HASWEAPON = False
WEAPONNAME = Minigun
TINT = 13

[UNARMED]
HASWEAPON = True
WEAPONNAME = Unarmed
TINT = 0

[CARBINERIFLE]
HASWEAPON = True
WEAPONNAME = CarbineRifle
TINT = 2
HASCOMPONENT0 = False
COMPONENT0 = CarbineRifleVarmodLuxe
HASCOMPONENT1 = True
COMPONENT1 = CarbineRifleClip01
HASCOMPONENT2 = True
COMPONENT2 = AtArSupp
AMMOINWEAPON = 9998
";

            var weapons = PocWeaponsParser.Parse(sample);

            Assert.AreEqual(1, weapons.Count);
            Assert.AreEqual("CarbineRifle", weapons[0].WeaponName);
            Assert.AreEqual(9998, weapons[0].Ammo);
            Assert.AreEqual(2, weapons[0].Tint);
            Assert.AreEqual(2, weapons[0].ComponentNames.Count);
            Assert.AreEqual("CarbineRifleClip01", weapons[0].ComponentNames[0]);
            Assert.AreEqual("AtArSupp", weapons[0].ComponentNames[1]);
        }
    }
}
