using NUnit.Framework;
using UnityEngine;
using System.Linq;
using Deadlock;
public class DomainTests {
    [Test] public void ManagedChecks(){Checks.Main();}
    [Test] public void ResourcesAreLoadable(){
        var defs=Resources.LoadAll<VehicleDefinition>("Cars");
        Assert.AreEqual(5,defs.Length);
        foreach(var car in defs)Assert.IsTrue(JsonUtility.FromJson<BodyData>(Resources.Load<TextAsset>("Bodies/"+car.model).text).Valid());
        var choices=Resources.LoadAll<UpgradeDefinition>("Perks");
        Assert.AreEqual(41,choices.Select(c=>c.data.id).Distinct().Count());
        Assert.AreEqual(10,Resources.LoadAll<RoundDefinition>("Rounds").Length);
        Assert.AreEqual(6,Resources.LoadAll<WeaponDefinition>("Guns").Length);
        Assert.IsNotNull(Resources.Load<Material>("Paint"));
    }
    [Test] public void SaveRoundTrip(){
        var p=new Profile{currency=6,best=7};
        Assert.IsTrue(MetaProgressionManager.Buy(p,"SUV"));
        var result=SaveSystem.Normalize(JsonUtility.FromJson<Profile>(JsonUtility.ToJson(p)));
        Assert.AreEqual(3,result.currency);Assert.Contains("SUV",result.unlocks);Assert.AreEqual(7,result.best);
    }
}
