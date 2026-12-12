package com.slidoo.auth;

import android.app.Activity;
import android.content.Intent;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;
import com.google.android.gms.tasks.Task;
import com.unity3d.player.UnityPlayer;
import org.json.JSONObject;

@androidx.annotation.Keep
public final class SlidooPlayGames {
    private static boolean initialized;
    private static void reply(String target, String request, String state, String player) {
        try {
            JSONObject json = new JSONObject(); json.put("request", request);
            json.put("state", state); json.put("player", player);
            UnityPlayer.UnitySendMessage(target, "OnPlayGamesResult", json.toString());
        } catch (Exception ignored) { }
    }
    public static void authenticate(String target, String request) {
        Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(() -> {
            try {
                int id = activity.getResources().getIdentifier("slidoo_games_app_id", "string", activity.getPackageName());
                if (id == 0 || "0".equals(activity.getString(id))) { reply(target,request,"not_configured",""); return; }
                if (!initialized) { PlayGamesSdk.initialize(activity); initialized = true; }
                PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(task -> {
                    if (!task.isSuccessful() || !task.getResult().isAuthenticated()) {
                        reply(target,request,"not_authenticated",""); return;
                    }
                    PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(player -> {
                        if (player.isSuccessful() && player.getResult() != null)
                            reply(target,request,"authenticated",player.getResult().getPlayerId());
                        else reply(target,request,"failed","");
                    });
                });
            } catch (Exception e) { reply(target,request,"failed",""); }
        });
    }
    public static void perform(String target, String request, String playerId, String operation, String id, long value) {
        Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(() -> {
            try {
                PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(player -> {
                    if (!player.isSuccessful() || player.getResult() == null || !playerId.equals(player.getResult().getPlayerId())) {
                        reply(target,request,"account_changed",""); return;
                    }
                    try {
                        Task<?> task;
                        if ("score".equals(operation)) task = PlayGames.getLeaderboardsClient(activity).submitScoreImmediate(id,value);
                        else if ("unlock".equals(operation)) task = PlayGames.getAchievementsClient(activity).unlockImmediate(id);
                        else {
                            Task<Intent> ui = "leaderboards".equals(operation)
                                ? PlayGames.getLeaderboardsClient(activity).getAllLeaderboardsIntent()
                                : PlayGames.getAchievementsClient(activity).getAchievementsIntent();
                            ui.addOnSuccessListener(intent -> {
                                try { activity.startActivityForResult(intent, 7401); reply(target,request,"ok",playerId); }
                                catch (Exception e) { reply(target,request,"failed",playerId); }
                            }).addOnFailureListener(e -> reply(target,request,"failed",playerId));
                            return;
                        }
                        task.addOnSuccessListener(result -> reply(target,request,"ok",playerId))
                            .addOnFailureListener(e -> reply(target,request,"failed",playerId));
                    } catch (Exception e) { reply(target,request,"failed",playerId); }
                });
            } catch (Exception e) { reply(target,request,"failed",""); }
        });
    }
}
