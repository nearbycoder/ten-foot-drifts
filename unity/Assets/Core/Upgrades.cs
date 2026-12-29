using System.Collections.Generic;

namespace TenFoot
{
    /// <summary>The depot wall. Ids are used by the truck, the depot scene and the sounds: do not rename them. Costs are tuned by the balance bot.</summary>
    public static class Upgrades
    {
        static Upgrade U(string id, string name, string blurb, Slot slot, double cost, int max = 1, double growth = 2.2, bool big = false, string needs = null, string group = null, Region from = Region.Village, bool tune = false, string model = null, Coin coin = Coin.Pounds) => new() { Id = id, Name = name, Blurb = blurb, Slot = slot, Cost = cost, Max = max, Growth = growth, Big = big, Needs = needs, Group = group, From = from, Tune = tune, Model = model, Coin = coin };
        public static readonly List<Upgrade> All = new()
        {
            // ---- blades: one on the front at a time, swapped for nothing
            U("blade_2", "The Proper Blade", "Wider than the one that came with the lorry, and nobody has driven it into a church.", Slot.Blade, 40, group: "blade", big: true, model: "blade_2"),
            U("blade_v", "The Vee", "Splits a drift down the middle and throws half each way. Deep snow stops arguing.", Slot.Blade, 2400, group: "blade", big: true, from: Region.Lake, model: "blade_v"),
            U("blower", "The Blower", "Eats snow at the front and posts it over the hedge. No banks. Aim the chute at things.", Slot.Blade, 38000, group: "blade", big: true, from: Region.Pass, model: "blower"),
            U("rotary", "The Rotary", "Came off a train. Does not know it is not on a train.", Slot.Blade, 850000, group: "blade", big: true, from: Region.City, model: "rotary"),
            U("edge", "Sharper Edge", "Carbide. Takes the crust off, and the paint, and most of a cattle grid.", Slot.Front, 55, 4, 3.0, tune: true),
            U("mouldboard", "Taller Board", "More blade for the snow to climb before it comes over the bonnet.", Slot.Front, 50, 5, 2.6, tune: true),
            U("wing_r", "Wing Plough", "Folds out on the right. Clears the lane you are not in.", Slot.Front, 450, big: true, model: "wing_r"),
            U("wing_l", "The Other Wing", "For symmetry. The vicar asked.", Slot.Front, 6500, big: true, needs: "wing_r", from: Region.Lake, model: "wing_l"),
            U("carbide", "Ice Shoe", "Rides on the ice and polishes it. Skaters pay for a mirror.", Slot.Front, 2800, big: true, from: Region.Lake),
            U("flame", "Flame Bar", "Hold to breathe fire. Melts what is ahead, and it is lovely in the cab.", Slot.Front, 75000, big: true, from: Region.Pass, model: "flame_bar"),
            U("flame_long", "Longer Flame", "The gas board has asked us not to describe it.", Slot.Front, 900, 3, 2.6, needs: "flame", from: Region.Pass, tune: true),
            U("probe", "The Long Pole", "Feels ahead for what is under there. It hums when it finds a car.", Slot.Front, 300, big: true, model: "probe"),
            // ---- back
            U("brine", "Brine Tank", "Salt water out of the back. Finishes what the blade left, and eats crust.", Slot.Back, 1700, big: true, from: Region.Lake, model: "brine_tank"),
            U("beet", "Beetroot Brine", "Works to minus thirty. The roads are pink now. People drive further to see them.", Slot.Back, 24000, big: true, needs: "brine", from: Region.Pass),
            U("brine_wide", "Wider Spray", "Now also does the pavements.", Slot.Back, 700, 3, 2.5, needs: "brine", from: Region.Lake, tune: true),
            U("grit", "Gritter", "Grit on the road behind you. Traffic stops tiptoeing.", Slot.Back, 380, big: true, model: "gritter_disc"),
            U("tow", "Tow Hook", "Drive up to a buried car and it comes out in one go, looking embarrassed.", Slot.Back, 520, big: true, model: "tow_hook"),
            U("sledge", "Passenger Sledge", "Carries people home. They bring biscuits, and they tell people about you.", Slot.Back, 8500, big: true, from: Region.Lake, model: "sledge"),
            U("ballast", "Ballast", "Two tonnes of sandbags. She stops bouncing off things.", Slot.Back, 90, 4, 2.7, tune: true, model: "ballast"),
            // ---- engine
            U("engine", "Engine Tune", "She coughs less, and pushes more.", Slot.Engine, 45, 8, 1.95, tune: true),
            U("gearbox", "Gearbox", "Finds third. Third was behind the seat.", Slot.Engine, 60, 6, 2.3, tune: true),
            U("boost", "Run-Up", "Hold to wind her up, let go to hit the drift like you mean it.", Slot.Engine, 220, big: true, model: "stack"),
            U("boost_long", "Bigger Run-Up", "You may want to warn the drift.", Slot.Engine, 500, 3, 2.6, needs: "boost", tune: true),
            U("chains", "Snow Chains", "Grip on ice and on the hairpins. Sounds like a ghost with a job.", Slot.Engine, 4200, big: true, from: Region.Lake, model: "chains"),
            U("horn", "Air Horns", "Snow falls off roofs. Snow falls off mountains.", Slot.Engine, 14000, big: true, from: Region.Pass, model: "horn"),
            // ---- cab
            U("heater", "Cab Stove", "With a chimney. The inspector has been told it is a hat.", Slot.Cab, 50, 6, 2.35, tune: true, model: "heater"),
            U("rug", "Draught Excluders", "Tartan. Everywhere. The cold gives up looking for a way in.", Slot.Cab, 60, 5, 2.5, tune: true, model: "rug"),
            U("flask", "Flask of Tea", "One full warm-up, anywhere, when you need it. Refilled at any warm place.", Slot.Cab, 160, big: true, model: "flask", coin: Coin.Pounds),
            U("lights", "Roof Lamps", "Four of them. Owls have complained.", Slot.Cab, 240, 3, 3.0, model: "light_bar"),
            U("aerial", "Better Aerial", "Pauline comes in clear, and says where people are stuck.", Slot.Cab, 2, big: true, coin: Coin.Biscuits, model: "aerial"),
            U("cat", "Cab Cat", "Sits on the vent. While she is there the stove never quite goes out.", Slot.Cab, 6, big: true, coin: Coin.Biscuits),
            // ---- crew
            U("driver_1", "Hire Moira", "Shows up with her own spade. Drive a round once and she will drive it for ever, exactly your way.", Slot.Crew, 5, big: true, coin: Coin.Biscuits, model: "moira"),
            U("driver_2", "Hire Desmond", "Used to drive the mobile library. Very smooth on corners.", Slot.Crew, 14, big: true, coin: Coin.Biscuits, needs: "driver_1", from: Region.Lake, model: "person_b"),
            U("driver_3", "Hire the Twins", "One steers, one shouts. Counted as one for tax.", Slot.Crew, 30, big: true, coin: Coin.Biscuits, needs: "driver_2", from: Region.Pass, model: "person_d"),
            U("driver_4", "Hire the Vicar", "He says he feels called. He also says he has a heavy goods licence.", Slot.Crew, 60, big: true, coin: Coin.Biscuits, needs: "driver_3", from: Region.City, model: "person_f"),
            U("driver_fast", "Hot Dinners", "Drivers go faster when there is a pie at the end of it.", Slot.Crew, 300, 5, 2.6, needs: "driver_1", tune: true),
            U("dispatch", "Dispatch Board", "A map, some pins, and Joan. Drivers pick their own rounds, and their rounds pay double.", Slot.Crew, 24, big: true, coin: Coin.Biscuits, needs: "driver_2", from: Region.Pass),
            // ---- town
            U("roadfund", "Road Fund", "The council finds some money. Nobody asks where.", Slot.Town, 80, 10, 2.15, tune: true),
            U("market", "Snow Exchange", "Somebody in the south is buying snow. By the cubic metre. Do not tell them.", Slot.Town, 3200, big: true, from: Region.Lake),
            U("teastall", "Tea Stall", "Put one down where you stand. Somewhere warm, wherever you want it.", Slot.Town, 8, 3, 1.8, big: true, coin: Coin.Biscuits, from: Region.Lake, model: "tea_stall"),
            U("bus", "The 42", "One bus, one route: as far as your roads join up. Every new road makes it pay more.", Slot.Town, 16, big: true, coin: Coin.Biscuits, from: Region.Pass, model: "bus"),
            U("bunting", "Bunting", "Opened roads look like somebody meant it. People stop to look, and spend.", Slot.Town, 3, big: true, coin: Coin.Biscuits, model: "bunting"),
            U("gritbins", "Grit Bins", "On every corner. Opened roads stay quick, and first passes pay more.", Slot.Town, 260, 4, 2.7, tune: true, model: "grit_bin"),
            // ---- spring: whoever joins you when a place thaws. One of each pair.
            U("sp_urns", "Mrs Aldous and the Urns", "Every warm place reaches twice as far.", Slot.Spring, 1, group: "sp0", big: true, coin: Coin.Spring, model: "person_c"),
            U("sp_spanners", "Mr Aldous and the Spanners", "Whatever the depot sells in pounds costs a third less. Biscuits are still biscuits.", Slot.Spring, 1, group: "sp0", big: true, coin: Coin.Spring, model: "person_b"),
            U("sp_skaters", "The Skating Club", "No ice left, so they have taken up roller skates. All traffic pays half as much again.", Slot.Spring, 1, group: "sp1", big: true, coin: Coin.Spring, from: Region.Lake, model: "skater"),
            U("sp_anglers", "The Anglers", "Meltwater runs in the ditches: whatever you throw beside a road melts by itself.", Slot.Spring, 1, group: "sp1", big: true, coin: Coin.Spring, from: Region.Lake, model: "person_g"),
            U("sp_guide", "The Mountain Guide", "No hill slows you down any more.", Slot.Spring, 1, group: "sp2", big: true, coin: Coin.Spring, from: Region.Pass, model: "person_a"),
            U("sp_brass", "The Brass Band", "The run-up charges by itself, in time with the tuba.", Slot.Spring, 1, group: "sp2", big: true, coin: Coin.Spring, from: Region.Pass, model: "person_e"),
            U("sp_trams", "The Tram Drivers", "They want somebody to race. Your drivers go twice as fast, and are paid for it.", Slot.Spring, 1, group: "sp3", big: true, coin: Coin.Spring, from: Region.City, model: "person_b"),
            U("sp_cinema", "The Projectionist", "Opened streets light the ones next to them. Anything beside an open road starts half done.", Slot.Spring, 1, group: "sp3", big: true, coin: Coin.Spring, from: Region.City, model: "person_g"),
        };
    }
}
