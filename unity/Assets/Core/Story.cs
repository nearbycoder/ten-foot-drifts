using System;
using System.Collections.Generic;

namespace TenFoot
{
    /// <summary>Radio Mither, 97.3. Decides who says what, and when to keep quiet. The words themselves are in StoryLines below.</summary>
    public sealed class Story
    {
        readonly Rules r; readonly Dictionary<string, List<StoryLine>> cues = new(); readonly List<StoryLine> queue = new(); float gap = 1.2f, idle = 55; float quiet, look; int turn; uint seed = 97; bool begun;
        public Story(Rules rules) { r = rules; foreach (var l in StoryLines.All) { if (!cues.TryGetValue(l.Cue, out var q)) cues[l.Cue] = q = new List<StoryLine>(); l.Key = l.Cue + "." + q.Count; q.Add(l); } }
        bool Used(StoryLine l) => r.S.Flags.Contains(l.Key); float Rand() { seed = Noise.Mix(seed + 0x9e3779b9u); return (seed & 0xffff) / 65536f; }
        public bool Has(string cue) { if (!cues.TryGetValue(cue, out var q)) return false; foreach (var l in q) if (!Used(l)) return true; return false; }
        /// <summary>Something happened. A story cue plays all of its lines once; the others give one line each time and start again when they have all been heard.</summary>
        public void Cue(string id)
        {
            if (!cues.TryGetValue(id, out var q)) return; bool all = StoryLines.Whole(id); if (all) { int first = id.StartsWith("thaw") || id is "notice" or "ending" ? 0 : -1; if (id == "ending") { queue.Clear(); gap = MathF.Min(gap, .8f); } else if (first == 0) { queue.RemoveAll(l => l.Cue is "roads" or "low" || l.Cue.StartsWith("site") || l.Cue.StartsWith("buy")); gap = MathF.Min(gap, .8f); } /* big news goes first */ foreach (var l in q) if (!Used(l) && !queue.Contains(l)) { if (first >= 0) queue.Insert(first++, l); else queue.Add(l); } return; }
            if (queue.Count > 3) return; StoryLine pick = null; foreach (var l in q) if (!Used(l) && !queue.Contains(l)) { pick = l; break; }
            if (pick == null && StoryLines.Again(id)) { foreach (var l in q) r.S.Flags.Remove(l.Key); pick = q[(int)(Rand() * q.Count) % q.Count]; } if (pick != null) { if (id is "low" or "iced" or "towed") queue.Insert(0, pick); else queue.Add(pick); }
        }
        void Say(StoryLine l) { r.S.Flags.Add(l.Key); r.Raise(Ev.Radio, text: l.Text, who: l.Who); gap = 2.6f + l.Text.Length * .052f; quiet = 0; }
        /// <summary>One line at a time, with room to read it. When nothing happens for a while, somebody fills the silence.</summary>
        public void Tick(float dt)
        {
            if (!begun) { begun = true; if (r.S.PlayTime < 5) Cue("start"); for (int i = 1; i <= r.S.Act; i++) if (!r.S.Ended) Cue("act" + i); }
            if (r.S.TotalPounds > 3) Once("first"); if (r.S.Homecoming || r.S.Ended && (r.C.Depot - r.Truck).Len2 < 1600) Once("home"); /* over the last picture, not after it */ quiet += dt; if ((gap -= dt) > 0) return; if (queue.Count > 0) { var l = queue[0]; queue.RemoveAt(0); Say(l); idle = 70 + 45 * Rand(); return; }
            if (r.S.ThawRegion >= 0 || r.S.Ended && !r.S.Homecoming) return; if (quiet > 15 && (look -= dt) < 0) { look = 1; if (Why()) { idle = 70 + 45 * Rand(); return; } } if ((idle -= dt) > 0) return; idle = 70 + 45 * Rand(); Chat();
        }
        void Once(string id) { if (Has(id)) Cue(id); }
        /// <summary>The mystery comes out with the road, not with the clock: a slow driver and a fast one both know everything before the machine.</summary>
        bool Why()
        {
            if (r.S.Ended) return false; for (int a = 0; a <= r.S.Act; a++) { if (!cues.TryGetValue("why" + a, out var q)) continue; for (int i = 0; i < q.Count; i++) { if (Used(q[i])) continue; if (Told(a) * q.Count < i + (a == 4 ? .25f : .6f) && !(a < r.S.Act && Told(a + 1) > .3f)) return false; Say(q[i]); return true; } } return false;
        }
        /// <summary>0..1: how far a place is on its way to spring (the last one: how far up the road is open).</summary>
        float Told(int a) => a > 4 ? 0 : r.S.Thawed[a] ? 1 : a == 4 ? r.RegionProgress(4) : .5f * r.RegionProgress(a) + .5f * Mth.Clamp01(r.RegionDug(a) / Rules.ThawNeed);
        static readonly string[] Late = { "site_cinema", "site_statue", "site_tram_12", "site_fountain", "site_post_city" };
        /// <summary>What came up with the city streets first, then a joke, then (with the better aerial) somebody who is stuck.</summary>
        void Chat()
        {
            turn++; int act = r.S.Act; if (r.S.Ended) { if (!Pool("after")) Refill("after"); return; } if (r.S.Thawed[3]) foreach (var k in Late) if (Pool(k)) return;
            if (turn % 3 == 2 && r.T.Aerial) { var t = r.ProbeNear(r.Truck, 260); if (t != null) { r.Raise(Ev.Radio, t.Id, 1, "Somebody is stuck near you: " + t.Name + ". It is on your map now.", "Pauline", t.Pos); gap = 7; quiet = 0; return; } }
            for (int a = act; a >= 0; a--) if (Pool("idle" + a)) return; for (int a = 0; a <= act; a++) Refill("idle" + a);
        }
        bool Pool(string id) { if (!cues.TryGetValue(id, out var q)) return false; foreach (var l in q) if (!Used(l) && !queue.Contains(l)) { Say(l); return true; } return false; }
        void Refill(string id) { if (cues.TryGetValue(id, out var q)) foreach (var l in q) r.S.Flags.Remove(l.Key); }
        static readonly int[] RoadMarks = { 3, 8, 16, 28, 45, 65, 90 };
        public void Opened(int seg) { int n = 0; foreach (bool b in r.S.SegOpen) if (b) n++; if (n == 1) Cue("road1"); else if (Array.IndexOf(RoadMarks, n) >= 0) Cue("roads"); }
        public void Dug(int site) { var t = r.C.Sites[site]; if (r.S.ThawRegion >= 0 && t.Key != "car_mayor") return; int n = 0; foreach (bool b in r.S.SiteOpen) if (b) n++; if (n == 2) Cue("site1"); /* the depot was never under */ if (t.Key == "car_mayor") Cue("mayor"); string k = "site_" + t.Key; if (!cues.ContainsKey(k)) k = "site_" + t.Kind; if (Has(k)) Cue(k); }
        public void Bought(string id, int level) { if (level == 1 && Has("buy_" + id)) Cue("buy_" + id); }
        /// <summary>What happened while you were out, in up to four lines.</summary>
        public string[] AwayLines(Away a)
        {
            var o = new List<string>(); int k = (int)(r.S.PlayTime % 97); o.Add("You were gone " + Words.Time(a.Seconds) + ". It snowed."); if (a.Pounds >= 1) o.Add(new[] { Words.Money(a.Pounds) + " came in off the roads. Nobody touched it.", "The roads made " + Words.Money(a.Pounds) + ". It is in the biscuit tin with the other money.", "Traffic paid " + Words.Money(a.Pounds) + ". One man paid twice. He liked it." }[k % 3]); else o.Add("Nobody drove anywhere, because there is nowhere open to drive. Yet.");
            if (r.S.Drivers.Count > 0) { var d = r.S.Drivers[k % r.S.Drivers.Count]; int rounds = d.Path.Length > 20 ? (int)(Math.Min(a.Seconds, 43200) / (d.Path.Length * .1 * 6 / Math.Max(1, r.T.DriverSpeed))) : 0; if (rounds > 0) o.Add(d.Name + " did the round " + (rounds == 1 ? "once" : rounds == 2 ? "twice" : Words.Num(rounds) + " times") + new[] { ". Exactly your way, including the wobble.", " and would like it known that nobody asked.", ". There is a new dent. It is being discussed." }[(k / 3) % 3]); }
            if (a.Seconds > 43200) o.Add("After twelve hours the till was full, so they stopped putting money in it."); else o.Add(new[] { "Somebody has knitted the lorry a hat.", "Pauline played your song. You do not have a song. You do now.", "The stove was kept in for you.", "Nothing froze that was not frozen already." }[(k / 7) % 4]); return o.ToArray();
        }
    }

    public sealed class StoryLine { public string Cue, Who, Text, Key; }
    /// <summary>Every word that goes out on the air. Nothing longer than 150 characters.</summary>
    public static class StoryLines
    {
        const string P = "Pauline", M = "Moira", V = "The Vicar", T = "Train Committee", Y = "The Mayor", H = "Mr Halloran";
        /// <summary>Cues that play every line in order, once.</summary>
        public static bool Whole(string id) => id is "start" or "first" or "road1" or "site1" or "notice" or "ending" or "home" or "endless" || id.StartsWith("act") || id.StartsWith("thaw"); public static bool Again(string id) => id is "low" or "iced" or "towed" or "avalanche";
        public static readonly List<StoryLine> All = new(); static void L(string cue, string who, params string[] text) { foreach (var t in text) All.Add(new StoryLine { Cue = cue, Who = who, Text = t }); }
        static StoryLines()
        {
            // ---- the first minutes
            L("start", P, "This is Radio Mither, ninety-seven point three. It is day ninety. It is snowing.", "If that is an engine I can hear, then good morning, whoever you are.");
            L("first", P, "Somebody is ploughing. I can see tarmac. I had forgotten it was that colour.");
            L("road1", P, "Here is the traffic news. There is some.");
            L("site1", P, "If you have been dug out today, do the decent thing. Biscuits. Not the plain ones.");
            L("roads", P, "A car has gone past. Then the same car came back. He was only checking.", "There is a queue in Little Mither. People drove out specially to join it.", "I counted eleven cars this morning. I waved at nine. The other two know what they did.", "The road map has been taken out of History and put back in Geography.", "Somebody has complained about the traffic. We are having it framed.", "The rush hour has returned. It is four minutes long and everybody enjoyed it.", "Every light on the hill is on tonight. I turned mine off to look at them.");

            // ---- things that were under there
            L("site_House", P, "A light is on that was off yesterday. I know whose it is. I am not crying, it is the radiator."); L("site_House", M, "They had been living upstairs. They came down today and found the biscuits they hid from each other.");
            L("site_car_moira", P, "Found: one car, handbrake on, indicator still going. That is a very good battery."); L("site_Car", M, "He says he only pulled over for a minute. That was in the autumn.");
            L("site_van_post", P, "The post van is out. If you sent somebody a birthday card in October, they are about to be very touched."); L("site_Van", P, "That is another van back on its wheels. He asked what day it is. He has asked to be told again, slower.");
            L("mayor", Y, "That is my car. I had only nipped in for the trailers.");
            L("site_Bus", P, "The bus is out. The driver has asked me not to say how late it is. It is about eleven weeks.");
            L("site_PhoneBox", P, "The phone box is out, and there is a queue. The man at the front is ringing the man behind him.");
            L("site_post_city", P, "The post box is open. Ninety days of letters, and most of them ask where the post is.");
            L("site_bandstand", P, "They have found the bandstand. The band says it was never lost. The band was in it.");
            L("site_church", V, "The church is out. Attendance has doubled, to eight. One is a heron.");
            L("site_pub", P, "The pub has been dug out. It never closed. Eleven people would like to know who won.");
            L("site_school", P, "The school has been found. Several children have rung in, asking you to put it back.");
            L("site_shop", P, "The shop is open. There is a sale on snow shovels. There is some bitterness about the timing.");
            L("site_statue", P, "They have uncovered the founder. He is pointing at Mount Dither. He looks as if he tried to tell us.");
            L("site_fountain", P, "The fountain is running. A man has sat down beside it with his sandwiches, as if none of this ever happened.");
            L("site_swing", P, "The swings are out. The first person on them was forty-six.");
            L("site_bench_mere", P, "A bench has been found, with a flask on it, and a note: back in five minutes.");
            L("site_pack_kiosk", P, "The kiosk is open. The newspapers are three months old. He is still charging for them.");
            L("site_boat_margaret", P, "A boat has come up off the ice. The oars were in it. So was a sandwich. Do not.");
            L("site_ice_hut_green", P, "The Society for Silence has been found. They would like to thank you. They will be doing it by post.");
            L("site_hot_spring", P, "They have found the hot spring, and the parish council. The meeting is still quorate.");
            L("site_alpine_hotel", P, "The hotel is out. The guests have asked for one more week. Even the yodelling has not put them off.");
            L("site_bothy", M, "That hut has a stove, a chair and one spoon. I have been happy with less.");
            L("site_loco", T, "Minutes, item one: daylight. Proposed, seconded, and carried unanimously.", "Minutes, item two: a lorry has arrived from the front. The committee wishes it had thought of that.");
            L("site_tram_12", P, "A tram is out. The conductor would like it known that all tickets are still valid.");
            L("site_cinema", P, "The council has moved back into the council. It took them a while to find it. The film was very good.");
            L("site_sheep_fold", P, "Some sheep have been found. They had formed a committee as well. Theirs was better run.");
            L("site_screens", H, "You have dug out my thermometers. Minus nineteen. I had been writing down 'brisk' since October. Thank you.");
            L("site_Secret", P, "I am told you found something that is not on the map. I am told nothing else. Well done.", "Another one. Somebody hid these, you know. Somebody with a lot of time and a sense of humour.");

            // ---- cold
            L("low", P, "Your windows are going white, love. Somewhere warm, soon.", "That is frost on the inside. The inside is meant to be your side.", "The stove is down to one lump. There is a kettle on wherever there is a light on."); L("low", M, "You are getting cold. I can tell from the steering. Go and sit by somebody's fire."); L("low", P, "If you cannot feel your feet, they are the ones on the pedals. Go and get warm.");
            L("iced", P, "She has iced over. Stay put. Somebody always comes. It is that sort of county.", "Right, that is ice. Hazards on. There is a rope on its way, and a man attached to it.");
            L("towed", P, "They found you with a rope and a flask. They always do. Nobody is counting.", "Back in the warm. They have stopped asking how you do it. They just bring the rope."); L("towed", M, "I towed you in. You were asleep. You said 'left a bit', and you were right."); L("towed", P, "The man who towed you says not to mention it. He has mentioned it to everybody.", "Towed in again. It was tomato soup this time. Standards are rising.", "You have been towed. It happens to everybody. It happens to you quite a lot.");
            L("avalanche", P, "That was the sound of a mountain putting its shopping down.", "The slope has come down. The seismograph at the school drew a hat."); L("avalanche", T, "Minutes. A noise was heard. The committee resolved not to ask."); L("avalanche", M, "Dad did that with a trumpet. He could not play the trumpet. It never seemed to matter.");
            L("route", M, "I have got that. Wide at the gate, slow at the corner, and you hum at the end.", "Again? No, no. I liked it. I will do it till the wheels come off.");

            // ---- places
            L("act1", P, "You have left the village. On purpose. By road. Let me just write that down.", "That is Spoon Mere ahead. The ice is two feet thick, and so is the man who tested it."); L("act1", M, "Dad used to plough that lake so we could skate. Go over it clean and it comes up like a mirror.");
            L("act2", P, "That is the Elbow. Nine bends. The council only paid for six."); L("act2", T, "Minutes of the 8.14 to Great Mither, day ninety. Present: everybody. Apologies: the timetable."); L("act2", P, "If a slope looks as if it is listening, it is. Stop underneath and sound your horn. Then do not stop underneath.");
            L("act3", P, "Great Mither. Population forty thousand. You are driving past their bedroom windows. Wave."); L("act3", Y, "This is the Mayor, speaking from the Regal, screen two. We govern between showings.", "The streets are nine metres below you. We have kept them just as you left them.");
            L("act4", P, "That is Mount Dither. The weather comes from up there. I mean that quite literally."); L("act4", H, "Station here. Halloran. I am obliged to tell you that it will snow. I am obliged to tell you daily."); L("act4", P, "He sounds nice. He sounds like a man who has talked to nobody but a barometer since the autumn.");

            // ---- spring
            L("thaw0", P, "Hang on. The gutters are running. Little Mither, that is not snow. That is a drip."); L("thawed0", V, "There is a daffodil by the bandstand. I have had to ask people to form a queue."); L("thawed0", "A crossed line", "Clause four: does not apply to places in use. You put it back in use. All quite proper. I was never on this line.");
            L("thaw1", P, "Spoon Mere has gone soft at the edges. Skaters, off. Swimmers, not yet. Derek, I can see you."); L("thawed1", P, "The anglers report that the fish are back, and will not say where they have been."); L("thawed1", M, "You can hear the stream from the road. I had stopped noticing I could not.");
            L("thaw2", T, "Minutes. A window was opened. A motion to close it again was defeated, nine to one."); L("thawed2", T, "The 8.14 will depart shortly. The committee is therefore dissolved. Several members are in tears."); L("thawed2", P, "There are lambs on the Elbow. They take the bends better than the council does.");
            L("thaw3", Y, "The streets are going down. No. The snow is. The streets are coming up. I shall need a new speech."); L("thawed3", Y, "I have walked out of the cinema by the front door. It is a weekday. I had no idea.", "There is an envelope for you at the Regal, behind the popcorn. It has been marked urgent since day three.");
            L("notice", Y, "That is the Further Notice. One page. Keep it dry. I do see the difficulty."); L("notice", P, "You have the thing that stops the snow, and it is on your dashboard. Mind the bends.");
            L("ending", H, "Thank you. That all seems to be in order. Give it a moment. It has a lot to read."); L("ending", P, "This is Radio Mither. It is... hold on. I am going outside.", "There are stars. I am told they were there the whole time."); L("ending", M, "Drive home slowly. Everybody is out on the verge. They have been practising waving.");
            L("home", M, "Dad would have parked her straighter. He would have been so pleased, though."); L("home", P, "This is Radio Mither. Tomorrow's forecast: no idea. Isn't it lovely. Goodnight.");
            L("endless", H, "I have had a new form. It is from Moira. It says: one more day, please, only at night. Granted.");

            // ---- why it has not stopped
            L("why0", P, "The forecast comes down the wire at six each morning. It says snow. It has been right ninety times running.", "Nobody is that good. I once forecast my own birthday and was out by a day.", "I rang the weather station to ask when it stops. A man said he was not at liberty, and that he was sorry."); L("why0", M, "It was sunny that last morning, you know. Then the forecast came on, and it was not.");
            L("why1", P, "There is small print on the forecast. I found my good glasses. It says: issued under Form 9."); L("why1", V, "I looked up Form 9. The library has Form 8, which is fog, and Form 10, which is frogs. Nine is out on loan."); L("why1", P, "I have a theory. The forecast does not follow the weather. The weather follows the forecast. I have had to sit down.", "I read it out as sunny this morning, just to see. Nothing. It has to be on the right form, apparently.");
            L("why2", T, "Minutes, item four. The mail van holds one bag. In the bag is a carbon copy. It is a copy of Form 9.", "Form 9 reads, in full: snow, until further notice. It is signed, stamped, and initialled by a cat."); L("why2", P, "Until further notice. So somebody has to give notice. So where is the notice. That word has gone strange now."); L("why2", T, "Under 'reason for request' it says: see attached letter. The letter is not attached. The committee is livid.");
            L("why3", Y, "The Further Notice? Yes. We issued it on day three. We are not monsters. It is in the tray marked Out.", "It could not be delivered, because the road was closed, because of the snow. We did see the funny side. Once.", "We have found the letter. It is in crayon. 'Dear Weather. Please can it snow until nobody can go to work.'", "'My dad drives the snowplough so he works when it snows. But if there is TOO MUCH even he can stay home.'", "It is dated forty-one years ago. The station answers its post in the order it arrives. There was a backlog."); L("why3", M, "Could somebody read me that letter again. The bit about the dad.", "It was me. I was seven. I put a stamp on it and everything. I have been digging out my own snow day.");
            L("why4", H, "I only work the machine. A form goes in and the weather comes out. I have been asking for a form since October.", "I could not simply stop it. People would want all sorts. There would be hail for enemies."); L("why4", M, "That lorry was Dad's. He named her Maureen, after Mum. He said both were hard to start and worth it.", "I thought the letter had not worked. Then one day it snowed to the sills and he stayed home. We made soup."); L("why4", P, "Ninety days, and nobody in this county has eaten alone. I looked into it. I thought somebody should say."); L("why4", H, "I have put the outside light on for you. It is not regulation.");

            // ---- filling the silence
            L("idle0", P, "Lost and found. Found: a glove. Lost: everything else.", "The whist drive is on, if you can get there. If you can get there, please bring the table.", "Mrs Aldous has made soup for sixty. There are nine of them. They are being very brave.", "The shop has sold out of everything except one mango. It has been a talking point."); L("idle0", V, "Evensong is at six. Please enter by the upstairs window, and mind the font."); L("idle0", P, "The council met by telephone. A motion to blame the council was narrowly defeated.", "The snowman outside the post office has been there so long that he gets post.", "Now the weather. Look out of the window. That was the weather."); L("idle0", V, "This week's sermon is on patience. It has been postponed."); L("idle0", P, "If you can hear scraping, that is progress. If it is coming from your roof, that is a pigeon.", "A request from the end cottage: anything at all with a beach in it.", "The library reminds you that fines are still being counted. It is not being nasty. It just likes counting.");
            L("idle1", P, "The skating club has made you an honorary member. There is a badge. There is, I am afraid, a song.", "The fishing results are in. One boot. It was his size, so he kept it.", "A car was seen doing thirty. There was applause."); L("idle1", M, "There is a lay-by past the lake where Dad kept a spare flask. I would not drink it now."); L("idle1", V, "Somebody has put eleven biscuits in the collection. I have banked nine."); L("idle1", P, "The duck is fine. Several of you rang. The duck is fine.");
            L("idle2", T, "Minutes, day ninety-one. The chess set is short of a bishop. The vicar's cousin is standing in.", "The quiet carriage has been silent for three months. It has been awarded a prize, quietly.", "The buffet car has closed, reopened under new management, and been given a star."); L("idle2", P, "Somebody shouted hello up in the pass. We are still getting it back.", "The tourist board says each of the nine bends is the best one. They have a rota."); L("idle2", M, "First gear going up, first gear coming down, and do not look at the view until you have stopped.");
            L("idle3", Y, "Council is suspended at twenty past seven each evening, owing to the good bit.", "We have now seen this film two hundred and nine times. I believe the dog did it.", "The rooftops have been given street names. You are on Chimney Road. The neighbours are lovely."); L("idle3", P, "The department store is open on the third floor. Shoes has become the way in. Shoes is thrilled.", "There has been a man in the hotel lift since October. He knows all the words to the music now, and it has none.", "The trams are ready when you are. They ring their bells at night to keep warm.");
            L("idle4", H, "Wind: yes. Visibility: I will let you know if I see any.", "I grow tomatoes under the lamp. They have names. I have said too much.", "My last visitor was a goat. It read the instruments and left."); L("idle4", P, "All of us down here are very... it is good driving. That is what I am trying to say.");
            L("after", P, "Good morning. The forecast says 'see for yourself'. I have never been so proud of a forecast.", "Little Mither is holding a fete. The theme is 'outside'.", "Somebody rang to ask what day it is. I said: a nice one."); L("after", H, "Form 1 came in this morning. 'Sunny spells.' I had to go and find the drawer."); L("after", M, "I still go out at six. There is nothing to plough. I just like being out in her.");

            // ---- the depot
            L("buy_blade_2", P, "The new blade is on. The church has put its gatepost back where it was, as a gesture of trust."); L("buy_engine", P, "That engine sounds different. It sounds as if it has had breakfast."); L("buy_heater", P, "There is smoke coming out of that lorry. I am told that is the idea."); L("buy_blade_v", M, "That is the Vee. Point it at the middle and do not apologise."); L("buy_blower", P, "The blower is fitted. If you live on the left-hand side, you now live somewhere deeper."); L("buy_rotary", T, "The rotary came off the front of our train. The committee would like a receipt.");
            L("buy_wing_r", P, "A wing plough. She takes up the whole road now, and so she should."); L("buy_flame", P, "The lorry is on fire. No. The lorry is fine. The fire brigade came to look, and asked for a go."); L("buy_boost", P, "You are backing up. Why are you backing up. Oh."); L("buy_horn", V, "Those are air horns. I know because the bells answered."); L("buy_brine", P, "Salt water on the roads. Every sheep in the county has looked up."); L("buy_beet", P, "If the road looks pink to you, it is beetroot, and it is not you. It works, and it goes with nothing."); L("buy_chains", M, "Chains on. They will hear you coming in the next county. Let them.");
            L("buy_tow", P, "If your car has just left backwards at speed, do not worry. You have been rescued."); L("buy_sledge", P, "There is a sledge on the back. Passengers are reminded to hold on, and to be nice to each other."); L("buy_aerial", P, "Is that better? You are coming in clear. You hum when you reverse. Did you know that?"); L("buy_cat", P, "There is a cat in the cab. Nobody hired it. It keeps the hours of a senior manager.");
            L("buy_driver_1", M, "I have brought sandwiches, a torch and some opinions. Show me a round."); L("buy_driver_2", "Desmond", "I drove the library for thirty years. I have never braked above a whisper."); L("buy_driver_3", "The Twins", "Left here. He heard you. Left. He heard you. LEFT."); L("buy_driver_4", V, "I have always wanted to say this. Ten four."); L("buy_dispatch", "Joan", "Joan here, on dispatch. I have a map. I have pins. I have waited all my life for this.");
            L("buy_bus", P, "The 42 is running. On time. People are finding it unsettling."); L("buy_bunting", P, "There is bunting. There was always going to be bunting."); L("buy_market", P, "The Snow Exchange is open. Snow is up two pence. Nobody laugh until the cheque clears."); L("buy_teastall", P, "There is a tea stall halfway to nowhere. The reviews are excellent. There is one review."); L("buy_carbide", M, "Now that is a proper finish. You could do your hair in that ice.");
        }
    }
}
