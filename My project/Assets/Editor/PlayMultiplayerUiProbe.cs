using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using PickleVerse.Multiplayer;
using PickleVerse.Multiplayer.UI;
using PlayMode = PickleVerse.Multiplayer.PlayMode;
public static class PlayMultiplayerUiProbe
{
    public static string Result = "idle";
    /// <summary>Start the play multiplayer UI probe after Unity has initialized the scene.</summary>
    public static void Start() { Result="running"; Run(); }
    /// <summary>Run the play multiplayer UI probe and serialize the result to JSON.</summary>
    static async void Run() { try { Result=Newtonsoft.Json.JsonConvert.SerializeObject(await Basic()); } catch(Exception e){ Result="FAIL "+e; Debug.LogException(e); } }
    /// <summary>Obtain the basic through find any object by type.</summary>
    public static async Task<object> Basic()
    {
        var p=UnityEngine.Object.FindAnyObjectByType<PlayMultiplayerPresenter>();
        var app=MultiplayerApp.Instance;
        double until=Time.realtimeSinceStartupAsDouble+20;
        while(app.Busy && Time.realtimeSinceStartupAsDouble<until)await Task.Delay(100);
        if(app.State!=FlowState.WaitingRoom||!p.Panel.Label("Heading").text.Contains("1V1")||!p.Panel.Find("Solo").gameObject.activeSelf)throw new Exception("Default room failed: "+app.Notice);
        if(app.DisplayName!=PickleVerse.Progression.ProgressionRuntime.Instance.Player.playerName||!p.Panel.Part("Solo").Part("Seat 1").Label("Name").text.StartsWith(app.DisplayName))throw new Exception("Local profile name binding failed");
        p.Panel.Press("Doubles Tab").onClick.Invoke(); while(app.Busy)await Task.Delay(100);
        if(app.Mode!=PlayMode.Doubles||!p.Panel.Label("Heading").text.Contains("2V2")||!p.Panel.Find("Duo Code").gameObject.activeSelf||string.IsNullOrEmpty(app.RoomCode))throw new Exception("Doubles binding failed");
        p.Panel.Part("Duo Code").Press("Copy").onClick.Invoke(); if(GUIUtility.systemCopyBuffer!=app.RoomCode)throw new Exception("Copy failed");
        p.Panel.Press("Find").onClick.Invoke(); await Task.Delay(2300);
        if(app.State!=FlowState.Delay||!p.Panel.Press("Cancel Search").isActiveAndEnabled)throw new Exception("Find/cancel button failed");
        string elapsed=app.Elapsed; p.Panel.Press("Cancel Search").onClick.Invoke();
        until=Time.realtimeSinceStartupAsDouble+10;
        while(app.Searching && Time.realtimeSinceStartupAsDouble<until) await Task.Delay(100);
        if(app.Searching||app.State!=FlowState.WaitingRoom)throw new Exception("Cancel failed");
        p.Panel.Press("Singles Tab").onClick.Invoke(); while(app.Busy)await Task.Delay(100);
        if(app.Mode!=PlayMode.Singles||!string.IsNullOrEmpty(app.RoomCode)||p.Panel.Find("Duo Code").gameObject.activeSelf)throw new Exception("Singles switch failed");
        // Private-room entry is now on ModeSelection; keep this backend smoke probe independent of that scene.
        await app.RoomService.SelectCustomAsync(PlayMode.Doubles);while(app.Busy)await Task.Delay(100);
        if(!app.Custom||app.Mode!=PlayMode.Doubles||p.Panel.Press("Start").interactable)throw new Exception("Custom host start guard failed");
        var result=new{passed=true,defaultRoom="1Vs1",name=app.DisplayName,duoCode=true,copy=true,cancelAt=elapsed,customNoReady=true};
        System.IO.File.WriteAllText("Docs/PlayMultiplayerUiTest.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        return result;
    }
}
