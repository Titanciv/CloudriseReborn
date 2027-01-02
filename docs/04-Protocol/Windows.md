# Windows messages

[Protocol index](../PROTOCOL.md)

| ID or exchange | Starts at | Meaning |
|---|---|---|
| 4 | Client | Use a portrait and a frame |
| 500, 184 | Client | Wear a title, take off the one of a place (1 or 2) |
| 423, 760 | Server | A portrait is new or gone |
| 461, 242, 751 | Server | All titles, a new one, one that is gone |
| 58 | Client | Mode of the poses: 2 the client changes them by itself, 0 it does not. The server answers with property 170. Property 168 is the stamp of the pose for standing, 169 that of a gesture, see [General page](../03-Systems/General-Page.md) |
| 85 | Client | Function of the General page by its number in `collection` |
| 467 | Client | RemoteInvokeToServer, allowlisted script and method |
| 714 | Server | RemoteInvokeToClient, exported handler |
| 467 | Client | Report a player: `scripts/common/complaint.lua`, Complaint with reason, pid, name and for `advertisement` and `rude` the source text of the chat line, if there is one. Reasons: negative, afk, advertisement, rude, waigua (cheating), gongzuoshi (gold farming). `custom` has reason, pid, text. No answer is known, the server writes a chat line. Read from the client scripts, not seen in the real client yet |
| 714 | Server | DesignFunction.SetSceneZoneListVisible with {zone = bool}, shows and hides named parts of the current map, also used for the decorations of festivals. Read from the client scripts, not seen in the real client yet |
| 467 → 714 | Client | Calendar: play_somethings_scheduler.RefreshRewardItem asks for ActivityRun.SetSignRewardTables with {{ID, szName, szTitle, szSignHelps, tSignRewards = {{tid, count}, ...}}}, number 0 for a day without a reward |
| 467 → 744 | Client | Calendar: play_somethings_scheduler.OnPlaySomethingsSigninRequesting signs in, activity_run.GetActivityRunReward("DailySign_1", day) takes an extra reward. Answer: SignDaily.bTodaySign, SignDaily.FirstSignTime (ms), Almanac.good1.dwBuffTID, ActivityRun.DailySign_1.Start, .State (days) and .GetReward.day, with the event AR_SignUpdate |
| 714 | Server | Calendar: ActivityRun.OpenUI(1) opens the window, without a number it opens or closes it (a click on the icon `SignDaily`, 118) |
| 78 → 278 | Client | Hint for beginners: number, value. Answer number, how often seen, value |
| 284 → 690 | Client | Hint is over: number, broken off. Property 445 counts |
| 332 → 768 | Client | Card of another player |
| 230 → 496 | Client | Equipment worn by another player |
| 354 → 155, 386 → 534 | Client | Glyph pages, configurations |
| 516 → 404 | Client | Item from a line in the chat |
| 410 → 651, 716 | Client | Opens the own card. 651: `{about, {[part]=piece}, {[layer]=piece}, stickers}`, `{[kind]={[id]=true}}` with what can be used, whether it was saved. 716: the card, opens the window |
| 251 → 651 | Client | Saves the card in the same form |
| 458 | Client | Line about oneself, at most 65 letters. Everybody nearby gets property 108 |
| 510, 147, 358, 79 | Client | Slot and boolean: one piece of the outfit. Boolean: clothes from the wardrobe. 0 ears or 1 tail and boolean. Boolean: weapon away outside of a fight |
| 105 | Client | Dice: lowest and highest number. The answer is a line on channel 64 |
| 402 | Server | Name of the set of lights that shines, time to go over |
| 490, 733 | Server | Scene, `{[name]=value}`: values of the map, such as `Scene.AreaGroup.nDayNightPhase`, `szCurDayNight`, `szNextDayNight`, `qwDayNightChangeTimestamp` |
| 714 | Server | `ActivityIcons.SetIconVisible(name, true)`: an icon beside the small map. `PracticeRouteNew.Open()` opens or closes the window of that name |
| 118 | Client | Name of an icon beside the small map that has been clicked |
| 744 | Server | Player, `{["\0\0" + path]=value}`, null, `{[event + "\|\0\0" + path]=value}`: values of a player that the client keeps by their path, such as `PracticeRouteNew.SeasonGoal.89.nFinish`. The event makes an open window look again. 361, 213 and 385 have the same form |
| 467 → 744 | Client | `activity_recommend.lua`: `SendSeosonGoalReward(goal)` (spelled like that) takes the gift of a goal, `SendSeasonGoalProgress(tier)` and `SendSeasonGoalRewardTotal(tier)` the prize of a tier |
| 467 → 14 | Client | `combat/buff/2015.lua`: `OnFollowPlayer(player)`. Walks like the way to a travel point, a line on channel 62 says when it ends |
| 656 → 467 | Client | Questions of programs: a box with the tag `yf_ride`, `zf_ride` or `yf_pet_smsumpet` and `pinfo={player, name}`. The answer calls `OnResponse(player, true or false)` of the file in combat/, `OnInviteRide(player)` of `zf_ride` is the entry in the menu of another player |
| 339 | Server | Achievements: `{[number]={now=, time=}}`, `time` in ms only for finished ones, then whether it is a change (true) or everything (false). Visited areas and maps come this way too, the client has no message to claim them. Properties 439 points, 440 points of collections, 1061 opens the page |
| 744 | Server | Best equipment so far: `Equip.PVEHistoryMaxEval`, `Equip.PVPHistoryMaxEval`, `Equip.HistoryMaxEval`, events `MaxEvalChange` and `MaxPVPEvalChange` when it has risen |
| 461 | Server | All titles: {[id] = {content?, start_time?, exist_time?}}, times in ms, both added are the end. Empty for one that lasts |
| 242, 661, 751 | Server | Title gained (id, info), lasts longer (id, info), gone (id) |
| 500, 184 | Client | Wear a title (id), take off the one at a place (1 over the head, 2 beside the name). Answered by property 175 |

RevivePanel.Open uses szNotice and button tables with bIsEnable, szText, dwCD and dwCostMoney. OnPlayerClickReviveButton types 1 here, 3 travel point, 5 leave instance. Reset 300, 253 and 15. Gestures require collection 587 then 85 and scripted buff 30000 (EmotionAct.dwEmotionActTID and qwStartTimeMS). Finger guess uses collection 1454, prompt 656 tag finger_guess, EmotionChooseResponse values 30 paper, 31 scissors, 32 rock. The result is a 378 line on channel 69, which the client lists as a system line (derived from finger_guess and chat_setting). The original also showed a win, loss or draw hint and counted achievement 1375, neither is built.

The 467 registry in Game.Windows accepts only registered script/function pairs. ModifyQuest, OnHomeOperationGuide, OnHomeOpenCraftFrame and OnHomeOpenHotkeyFrame are accepted without changing state. AcceptGuideQuest requires 4875 and exactly the two successors 4876 and 4877. Eligibility is checked separately. See [housing](Housing.md) and [dungeon entry](Finder.md).

## Rankings

Read from `modules/ranklist` and `addons/RankList`, not seen in the real client yet. What a list is, see [Rankings](../03-Systems/Rankings.md).

| ID | Sender | Content |
|---|---|---|
| 409 | Client | Asks for all lists when the window opens |
| 714 | Server | RankList, OnRankHeader(nil, nil, nil, tree). The original sends its table packed (574), this is what the client makes of it: {name, {ID, name, tableHeaderList}, ...} for each group |
| 275 | Client | List, page, chosen filter, ... |
| 764 | Server | Page, pages, lines, list, nothing. 15 lines a page |
| 467 | Client | `scripts/common/ranklist/get_ranklist_info.lua`, GetRankListItemBySubjectUID(list, kind, global, show it) |
| 714 | Server | RankList, OnUpdateMyRankInfo(found, list, place, show it) |

`tableHeaderList` is a list of columns and has object_type (0 player, 1 group, 2 alliance). A column has index (its place in a line), orderIndex, type (1 name, 2 value, 3 word), text, weight (part of the width) and format (`TIME_HOUR` and `DATE` in milliseconds). A line: 1 place, 2 number of the player or alliance, 3 name, or for a group {[player] = {name, vocation}}, 4 class, 5 to 7 values, 8 to 13 words.

Only numbers the window knows may be used, any other stops it with an error.

## Lessons

Read from the client scripts, not seen in the real client yet. Script `scripts/common/skilltrain/lesson.lua`, module SkillTrain.

| ID | Sender | Content |
|---|---|---|
| 467 | Client | StartLesson(lesson), OnClientClickStart(lesson, step), OnExitScene(nil, nil), GetLessonReward(lesson, or below 0 the group) |
| 714 | Server | StartTrainTrace(lesson), StartStep(lesson, step), UpdateTrace(lesson, step, count), CompleteLesson(), UpdateLessonState(lesson) |
| 744 | Server | SkillTrain.CurrentLesson, SkillTrain.CurrentStep, SkillTrain.Complete with the lesson, SkillTrain.Reward with the lesson or the group below 0 |

The client sends OnClientClickStart only if both values match its window, so they go before StartStep.
