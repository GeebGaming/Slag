using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Deadlock;
public class FlowTests {
    [UnityTest] public IEnumerator RunRestartAndTeams(){
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        var game=Object.FindFirstObjectByType<GameManager>();
        Assert.IsNotNull(game);
        Assert.AreEqual(GameState.Menu,game.Flow.State);
        foreach(bool teamMode in new[]{false,true}){
            game.teams=teamMode;game.NewRun();
            for(int n=0;n<90&&game.Flow.State!=GameState.Countdown;n++)yield return null;
            yield return null;
            Assert.AreEqual(GameState.Countdown,game.Flow.State);
            Assert.AreEqual(4,game.Cars.Count);
            Assert.AreEqual(1,Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,game.Run.index);Assert.Zero(game.Run.build.perks.Count);
            game.Round.countdown=0;yield return null;yield return null;
            Assert.IsTrue(game.Flow.Live);
            foreach(var bot in game.Cars.Where(c=>game.Player.Enemy(c)).ToArray())
                bot.Hurt(new DamageInfo(game.Player,5000,DamageType.Ballistic,game.Player.Center));
            yield return null;yield return null;
            Assert.AreEqual(GameState.Upgrade,game.Flow.State);
            Assert.Zero(Time.timeScale);
            int limit=10;
            while(game.Flow.State==GameState.Upgrade&&limit-->0)game.Choose(game.offers[0]);
            Assert.AreEqual(GameState.Garage,game.Flow.State);
            var run=game.Run;int kept=run.build.perks.Count;
            game.NextRound();
            yield return null;yield return null;yield return null;
            Assert.AreSame(run,game.Run);Assert.AreEqual(2,run.index);
            Assert.AreEqual(kept,run.build.perks.Count);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;Assert.IsNull(game.Run);
        }
    }
}
