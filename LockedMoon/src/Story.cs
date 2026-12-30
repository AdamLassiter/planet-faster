using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Everything that people wrote and left on the moon, in one place. STORY.md says what happened and in which order.
/// Each is a letter, an order, a list or a notice from somebody to somebody, never a tale. Only plain characters: the game's font has no others.
/// The names in front are written into saves. A text can be changed at any time, but a name that is no longer used has to move to <see cref="Retired"/>.</summary>
public static class Story
{
    public const string Warden = "MessageSender_warden1";

    static readonly (string id, string sender, string text)[] All =
    {
        // ---- Halfway House
        ("Odile1", "Odile, Halfway House", @"HOUSE RULES

1. Day crew pays in metal, night crew pays in ice. I don't do credit.
2. Cold? Burn sulfur. Hot? Melt ice. It's all on the shelf.
3. Nobody says ""schedule"" at my table.

Odile"),
        ("Odile2", "Odile, Halfway House", @"Ines,

Day 129. Bo fell asleep in the soup again. One hand kept tapping on my bench: one, a long wait, then two. I asked what song it was. Bo said, ""It isn't mine.""

Whatever you are all listening to over there, give Bo a week off from it.

Odile"),
        ("Odile3", "Odile, Halfway House", @"To whoever comes in:

Day 241. The last shuttle goes tonight and I'm on it. Ines, Bo, if you read this first, I waited as long as they let me.

The stores are unlocked. Take sulfur if you're going east and ice if you're going west. The door sticks. Lift it a little.

Odile"),
        ("View1", "Odile, Halfway House", @"Bo,

From up here you can count the beacons. We built ten. You said eleven, and I told you to get some sleep.

I owe you a soup.

Odile"),

        // ---- Day Station and the engines
        ("Harrow1", "Harrow, Day Station", @"TO: Meridian Project, head office
Day 131

Engine one was fired at full thrust for eleven minutes. We expected to see the sun move. It did not.

One engine is not enough. The contract says this moon will turn, and it will. Please release the money for the other five.

Harrow, site director"),
        ("Harrow2", "Harrow, Day Station", @"TO: all stations
Day 135

The long ridges are not ridges. Night Station was right about that, and I was wrong.

It changes nothing. We were paid to make this moon turn, and something is holding it. So:

Signals will find it.
The riggers will tie down what they can reach.
Lowgate will dig.

Harrow"),
        ("Tam1", "Tam, Day Station", @"Ines,

Day 226. Harrow has stopped drawing engines. This one is a ship. No seats, a very large hold, and a course that ends in the ground on your side of the moon.

I've locked the drawings in the safe and lost the reactors on purpose. Get your people out anyway.

Tam"),
        ("Harrow3", "Harrow, Day Station", @"To whoever finds this:

Day 240. The ship is sound. It still needs a charge, reactors, and cells that can stand the cold. Tam has seen to it that I have none of them.

Last night I walked over to the ridge and told it what the ship was for. It seemed wrong to do it behind its back.

I'm going home tomorrow. I have left the button connected. I'm not proud of that.

Harrow"),
        ("Engine1", "Harrow, Day Station", @"Tam,

For the file: mounts bent, casing burnt, rotation none.

Not for the file: it pushed back. I felt it through my boots, like leaning on a door when somebody is leaning on the other side.

One engine only makes it grip. If we ever do this again, it has to be all six in the same second.

H."),
        ("Engine4", "Tam, Day Station", @"Sorrel,

If you fly over: engine four isn't finished. I bolted the plates on so that it looks done from the air, because head office only ever looks from the air.

There are two of us left who can weld, and I don't want to any more. Please leave this out of your report.

Tam"),
        ("Lamps", "Tam, Day Station", @"LAMPS

Orange: day crew. Blue: night crew. White: Odile's. Nobody touches Odile's.

If you can see one, you aren't lost. If you can see two, you're on a road.

If you find one that isn't on my list, leave it be. It isn't in anybody's way.

Tam"),
        ("Shade", "Tam, Day Station", @"SHADE ROAD TO ENGINE 1

Wall to wall. Count to ten in each shadow. One person to a shadow.

Harrow does it in one run. Harrow has no eyebrows.

Tam"),
        ("Bore", "Harrow, Day Station", @"BORE NINE, WEST RIDGE

40 m: rock.
80 m: rock.
120 m: the bit came up soft, like wax.

It has been lying in the sun for longer than I can work out, and underneath it the rock has melted. Capped. If that ridge ever moves, stand well back from the hole it leaves.

Harrow"),
        ("Tent", "Tam, Day Station", @"Harrow,

You asked for anything unusual. The small ridges by the road have hair. Fine, black, about knee high. It leans towards you when you stop.

I put my hand on it and it pulled away, the way you would from a hot pan. I said sorry before I knew what I was doing.

Tam"),
        ("View2", "Harrow, Day Station", @"TO: survey desk

Please take the word ""knuckles"" off the map of the western ridge. The word is ""rises"". There are five of them.

Harrow"),
        ("Bridge", "Tam, Day Station", @"Odile,

Your cart is on the far side, and so is Dace. Both are in one piece. The bridge isn't.

Harrow is telling everybody it was a tremor. I was standing on it. The ground didn't shake. It closed, like a hand.

Shout if you want anything thrown across.

Tam"),
        ("Cave3", "Tam, Day Station", @"Harrow,

Take this one off the list of blocked ways. In spring it was full of rock. Now the rock is outside, in a neat pile.

It wasn't us. We don't do neat.

Tam"),

        // ---- Night Station
        ("Ines1", "Ines, Night Station", @"TO: Harrow
Day 110

The drill stops at two hundred metres. It doesn't break. It stops, as if somebody had put a hand on it.

There is a sound in the pipe. One beat, a long wait, two close together, a long wait. Nineteen days now, and never a second out.

What did you say we were drilling into?

Ines"),
        ("Bo1", "Bo, Night Station", @"Ines, don't be angry.

I knocked back. Spanner on the pipe, the way it does it: one, wait, two. It stopped. Then it did it again, and left a gap at the end.

I think the gap was for me.

Bo"),
        ("Ines2", "Ines, Night Station", @"TO: Harrow
Day 131

Whatever you did this morning, don't do it again. The beat went too fast to count, and the ice split from here to the bridge.

Bo says it isn't angry. When you think you're falling, you grab hold of something.

Is Odile's cart all right?

Ines"),
        ("Ines3", "Ines, Night Station", @"MINUTES, DAY 230

Proposed: that we go home and let it sleep. For: nine. Against: one.

Wren stays, and gets the pipe by the big ridge, the seeds, and everything that burns.

For whoever knocks next: one. Wait. Two. Wait. Then the same again. It answers if you get it right.

Ines"),
        ("Sledge", "Ines, Night Station", @"TO: anyone hauling on this road

There is a ridge across the bend. It wasn't there last week. Go round it, not over it.

And stay off the mere. The top is ice, but what's underneath runs, and it smokes, and it took both runners off sledge three. If this side ever gets warmer, don't wait to see it.

Ines"),
        ("View3", "Ines, Night Station", @"WATCH LOG, EAST LOOKOUT

Big ridge: up a hand's width. Down a hand's width. Forty seconds. Up again. Eight hours of that.

Wren, these are the real figures. For head office I wrote ""ground swell"".

Ines"),
        ("Cave5", "Ines, Night Station", @"Bo,

Was this you? There's a handprint in the ice over the doorway, on the inside. I put my hand against it to see whose it was.

It's mine. I've never been in here.

Ines"),
        ("Quiet1", "Ines, Night Station", @"Bo,

I dropped a spanner here on Monday and didn't hear it land. I came back on Tuesday, stood still, and heard a spanner land.

So the sound does go somewhere. Careful what you say up here.

Ines"),
        ("Lantern1", "Ines, Night Station", @"Tam,

Take these off your list, they aren't ours. We have eleven lamps on this road and I change the bulbs myself. These came up after yours were lit.

They go on when you walk in and off when you've gone. Somebody has worked out what we use lamps for.

Ines"),
        ("Lantern2", "Bo, Night Station", @"Ines,

I stood in the middle for an hour with my own light off. After forty minutes one came on at the far edge. Then the next one, this way. Then the next.

It wasn't sneaking up. I think it wanted me to see it coming.

Bo"),
        ("Sea2", "Bo, Night Station", @"Ines,

Walked in under the ice with a lamp. There are fish in the ceiling, all pointing the same way, mouths open.

They didn't freeze slowly. The whole sea was moving, and then it wasn't. Somebody put the brakes on.

Bo"),

        // ---- Wren, who stayed
        ("Scene4", "Wren, keeper", @"PLEASE LEAVE THESE HEATERS ON

They aren't for you. They're for the ground.

It was shivering.

Wren"),
        ("Nursery2", "Wren, keeper", @"Imke,

Your fern is fine. I come by on Thursdays with a can. It leans east, to the big ridge. I turn the pot, and by the next Thursday it's leaning east again.

I'm taking a cutting over there. I'd like to see what it makes of something that grew here.

Wren"),
        ("Quiet2", "Wren, keeper", @"Ines,

If you want it to hear you, you don't need the pipe. Come up here, sit down, and talk the way you'd talk to anybody.

I told it about the engine. I said you were all sorry. The beat was slower afterwards.

Wren"),
        ("Wren1", "Wren, keeper", @"Ines, for the next supply run, if there is one:

Day 12 alone. It isn't strong, it's sore. One side has been burning and the other freezing for longer than there have been people. If you lay like that, you'd hold on to something too.

Send whatever you have that stays cold in the sun, for the west side, and whatever stays warm in the ice, for here. I'll carry it down myself.

Wren"),
        ("Wren2", "Wren, keeper", @"Imke,

Day 40. I let the cutting from your fern fall over the edge. In the morning it was gone, and there was no wind.

I tried a tin of beans, too. It pushed the tin back.

Nothing from the stores, then. Only what has grown here. I wish you had left me more of it.

Wren"),
        ("Wren3", "Wren, keeper", @"To whoever comes next:

Day 71. The seeds are finished and so is the fuel. I tried to do with my hands what needs a whole warm world.

There are six engines, and there is a ship. Both would work. You should know that.

But everybody who came here told it to move. Nobody has ever asked. The pipe is outside.

Wren"),

        // ---- Signals and riggers
        ("Listen1", "Joss, signals", @"TO: Harrow
Bearings, all dishes, day 170

Evening: as set. All different.
Morning: 54, 54, 54, 54, and so on to dish thirteen.

There's your answer. Fifty-four degrees, under the big ridge in the east. I didn't turn them. The motors are still in their box.

Joss"),
        ("Listen2", "Joss, signals", @"Tam,

Harrow has painted my bearing on the side of a ship. I thought we were listening so that we could talk to it.

I've turned the dishes away again. They only move when nobody looks, so I'm writing this without looking down.

Tell Wren I'm sorry.

Joss"),
        ("Moor1", "Meridian Project, stores", @"MOORINGS, STORES LIST
Day 138

Cable, 90 mm: 18 lengths.
Anchor blocks, 60 tonnes: 9.

Purpose: to stop the south ridge getting any closer to the Ribs.

Ordered by: Harrow."),
        ("Moor2", "Rigger, second shift", @"Harrow,

Every morning we let the cables out by a hand's width. By evening they're tight again. It never pulls hard, and it only ever pulls north.

The crew are asking what we're keeping it from. I said I'd ask.

Rigger, second shift"),
        ("Ribs1", "Sorrel, survey pilot", @"TO: Meridian Project, head office
Day 160

The Ribs are not rock. Eleven pairs, each as tall as a mast. They're bones.

They aren't its own. That one is alive. This is a second one, and it died a very long time ago.

You will want to leave that out of the report. Please don't.

Sorrel"),
        ("Ribs2", "Odile, Halfway House", @"Harrow,

I took lunch down to your riggers and we ate it here, out of the wind. I know what this place is. Sorrel told me.

You've tied that poor thing down four hundred metres short of it. Go and look at which way it's pulling. Then tell me again that it's in our way.

Odile"),

        // ---- Lowgate
        ("Lowgate1", "Marsh, shift boss", @"WELCOME TO LOWGATE

We dig what the engines are made of. One street, no weather.

Breakfast at six. Both shifts eat at the same table. Boots off in the bunkhouse. Nobody goes past the grating alone.

Marsh"),
        ("Lowgate2", "Rook, assayer", @"TO: Harrow
Level two, hole eleven. Day 152

You said to dig where it gets warmer. The bit came up hot. I put it in the bucket and the bucket steamed. Nobody had drilled for two days.

So it's this way. I'd like it noted that I don't care for it.

Rook"),
        ("Lowgate3", "Pell, night shift", @"Marsh,

This week. Days: forty metres. Nights: a hundred and ten. Same tools, same rock.

You asked how we do it. We stopped pushing. If you wait a bit, it makes room.

Pell"),
        ("Lowgate4", "Iden, cook", @"Marsh, about the food order.

There are thirty-one of us. I lay thirty-four places, because that's how many plates come back empty.

I don't mind cooking for them. I'd just like to be told their names.

Iden"),
        ("Lowgate5", "Amsel, infirmary", @"INFIRMARY, MONTHLY REPORT

Coughs: none. Fractures: none. Cuts that hadn't closed by morning: none.

Visitors: one, night shift. Wanted something to stay awake. He says they all dream the same corridor, and he's nearly at the end of it.

Marsh, please come and see me about this.

Amsel"),
        ("Lowgate8", "Marsh, shift boss", @"NIGHT SHIFT. SIGN OUT, SIGN IN.

Down 11, up 11
Down 11, up 11
Down 11, up 12
Down 12, up 12

Kit, who is on the gate? That's twelve signatures and one handwriting.

M."),
        ("Lowgate9", "Rook, assayer", @"Kit,

Cancel the pipe. I ordered sixty lengths and we've used none. There are already two hundred metres of it down the new decline. Good work, dead level.

It isn't ours, and it's warm. Somebody has been watching how we do it, and thought we could use a hand.

Rook"),
        ("Lowgate11", "Kit, winding engine", @"Marsh,

The cage goes down empty and comes up with the rope wet. I've oiled everything there is to oil.

Now and then the wheel turns by itself. A hand's width, a wait, then twice. Night Station has been writing to everybody about a sound like that. Did you read it? I hadn't.

Kit"),
        ("Lowgate12", "Pell, night shift", @"Marsh,

We took the numbers off the signs down here. They only made people ask how much further it was.

Nobody asks now.

Pell"),
        ("Lowgate13", "Rook, assayer", @"TO: Harrow
End of the decline. Day 219

I'm stopping here. It isn't hard rock. It isn't rock.

Your order says to set the charges against the face. I touched the face with a drill, and it flinched. If you want charges here, come and do it yourself.

Rook"),
        ("Lowgate7", "Marsh, shift boss", @"Harrow,

Day 221. I'm closing Lowgate. Eleven went down at six and eleven came up, and I stood there and nodded to each of them.

I know everybody in this town. I've been sitting here ever since, trying to think who the tall one is.

Days are going home. Nights say they're staying.

Marsh"),
        ("Lowgate14", "Kit, winding engine", @"Marsh,

Went down to fetch them for the shuttle. The last door is bolted from their side. I knocked, and somebody knocked back. One. A wait. Two.

I'll hold the cage until midnight.

Kit"),
        ("Lowgate15", "Pell, night shift", @"Kit,

Sorry about the door. Harrow sent the charges down to us after Rook said no. We've brought them in here and taken them apart, so that nobody has to decide anything.

We were only going to stay until morning.

Pell"),
        ("Lowgate16", "Pell, night shift", @"Marsh,

Nobody is keeping anybody here. We came down to blow it up and sat down for a minute first. It's warm, and it notices when somebody leaves.

If you do come, bring blankets. Not for us.

Pell"),

        // ---- Those who came to build for later
        ("Forest1", "Vey, glassblower", @"Marsh,

Day 84. I cut a small one by the path, to melt down for your windows. It was back within the month, a little to the left.

They ring when you walk past. Please ask your people not to hang their coats on them. I don't think they're only trees.

Vey"),
        ("Forest2", "Vey, glassblower", @"DELIVERY NOTE, GLASSWORKS TO LOWGATE

Windows, as ordered: 8.
Windows, not ordered: 9.

Marsh, I didn't make the nine. They were on the bench this morning, still warm. They'll fit your frames, so somebody has measured them. No charge.

Vey"),
        ("Sea1", "Supply ship, log", @"LOG

Landed on the ice as instructed. Ice below us: 28 metres.
Second day: 19 metres.
Third day: 11 metres.

It isn't melting. We are going in, very gently, and it is closing over the top. Everybody is off.

Oriel, tell the others to land somewhere else."),
        ("Sea3", "Oriel, harbour master", @"Harrow,

Arrivals: none. Departures: none. You built me a harbour for a sea that will move once your moon turns.

It has moved before. There are tide lines in the ice cores, thousands of them, and then they stop. You only get tides on a moon that turns.

You keep asking how to start it. Ask why it stopped.

Oriel"),
        ("Sea5", "Oriel, harbour master", @"TO: the owner of sixty cases of gold

Your freight was set down on the ice on Monday. By Friday it was in the ice. Drill bits broken: nine. Drill bits left: none.

You were insured against loss. It isn't lost. I can see it from my window.

Oriel"),
        ("Nursery1", "Imke, gardener", @"TO: Meridian Project, head office
Spring report

Forty beds, planted with your seed. Soil right, water right. They come up, look around, and stop. Thirty-nine lost.

Bed forty isn't your seed. It's a fern that came up by itself behind the water tank. It is doing very well. I'd send you nothing but questions if I had more paper.

Imke"),
        ("Organ1", "Tamsin, geologist", @"TO: Harrow
Hill in the north-west, samples

Rock: basalt, six-sided, quite ordinary.
Sound: air goes in for twenty seconds and comes out for twenty. There is no wind up there.

Ines gets forty seconds for her ridge, on the other side of the moon. We don't think this is a hill with a hole in it. We think it's a hill with something breathing under it.

Tamsin, Hauke"),
        ("Organ2", "Hauke, geologist", @"Tamsin,

I took the tuner up. Every pipe is the same note, only lower and lower. I also counted the columns. You said to stop at four hundred, so I stopped at four hundred and twelve.

It went up a little when I sat down on the steps, so I clapped. It seemed rude not to.

Hauke"),
        ("Terrace1", "Hauke, geologist", @"TO: Harrow
Water survey, west

Hot water built these steps, and a lot of it, and one day it stopped. The spring isn't dry. The rock under it is still warm.

Something is lying on the pipe.

Hauke"),
        ("Terrace2", "Tamsin, geologist", @"TO: Harrow
Water survey, west. Second request

If it ever shifts its weight, this hillside will run again. That's hot water for a town, and nobody has to fire anything.

You asked what we'd need. Patience, mostly.

Is anybody reading these?

Tamsin"),

        // ---- Things that turn up
        ("Scene5", "Workshop, Day Station", @"Dace,

Rover 4 is back. We found it here, 1,100 metres from where you parked it. Brakes on, no tracks.

The tank is full. It was half empty when we lost it. Harrow wants to know who you lent it to, and whether they'd like the other three.

Workshop"),
        ("Scene8", "Hauke, geologist", @"Vey,

Is this one of yours? Black glass, six metres across, no seam. It doesn't touch the ground. I pushed your last letter under it, all the way through.

It's as warm as a hand, and wherever I stand, I feel I'm in front of it.

If it isn't yours, I think somebody is trying to show us something.

Hauke"),
        ("Scene9", "Dace, driver", @"ONE PILE FOR EVERY TIME IT SHOOK

I only did the first four.

Whoever is doing the rest: thank you. You're better at this than I am.

Dace"),

        // ---- After they had gone
        ("Ship1", "Sorrel, survey pilot", @"TO: Meridian Project, head office
Day 243

You asked me to measure the rotation once more. It is zero. Not nearly zero, like other locked moons. Zero to the last digit I have.

Nothing stops that exactly by itself. It is being held.

No answer from any station. Going lower to look.

Sorrel"),
        ("Ship2", "Sorrel, survey pilot", @"FLIGHT LOG, THIRD PASS

Three long ridges, all pointing the same way in. I said they look like fingers on a ball. Nobody laughed.

14:02 The nearest one isn't where it was.
14:03 Stones in the air. Climbing.
14:03 Not climbing."),
        ("Ship3", "Sorrel, survey pilot", @"To the recovery crew:

All four of us are well and walking. There are lamps to the north, so somebody must be home.

Head office will say we hit a hill. Look at the hull. There is no hill. We were caught, and put down.

I've left the good suits. Help yourselves.

Sorrel"),
        ("Ship4", "Sorrel, survey pilot", @"If you are following us:

Keep to the lamps. Every one of them is lit, all the way up the valley. The crews left days ago and nobody answers the radio.

So who is changing the bulbs?

We're going on to the kitchen. I hope there's soup.

Sorrel"),
        ("Wreck0a", "Parcel ship, pilot", @"TO: Meridian camp
Forty parcels, signature required. Day 246

I came in on your landing lights. Two rows, very straight, very well lit. Then I saw that the camp is on the other side of the ridge.

Who puts a landing strip here?"),
        ("Wreck0b", "Parcel ship, pilot", @"SORRY WE MISSED YOU

Nobody in at any station. I walked down both rows of lights to find whoever put them up.

They aren't connected to anything. They aren't even fixed to the ground. I think it heard me coming and did what you do when somebody's coming."),
        ("Wreck1a", "Glass hauler, second hand", @"TO: buyer

You asked why the glass is cold. It's from under the edge of a ridge, and it stays as it was on the day it was made. We had a thermometer and a piece of it in the oven for a week. Only the thermometer noticed.

We can get more. The ridge lies on it, but it doesn't seem to mind."),
        ("Wreck2a", "Somebody in the hold", @"There is no name on the hull because we painted it out. The pay was for a piece of it, any piece, as long as it was alive.

We took a small one. It must have so many.

If you're from the buyer, you're too late. Look aboard."),
        ("Wreck2b", "Somebody in the hold", @"To the others, if you come back:

I've put it outside, by the ridge. It was cold, so I gave it my blanket. In the morning the piece was gone and the blanket was folded.

It isn't angry. If it was, we wouldn't have landed this softly."),
        ("Wreck3a", "Ice tender, log", @"CARGO, ICE HARBOUR TO DAY STATION

Tank one: ice. Tank two: ice.
Tank three: empty when we left. Full now.

Oriel, I'd rather not open it. It's warm, and there's knocking."),
        ("Wreck4a", "Ship without a name, mate", @"Captain,

You needn't have walked all the way to that ridge in the west. It was closer this morning.

I'm staying with the ship. Come back before it gets here, or don't worry if you can't. It isn't hurrying."),
        ("Wreck4b", "Ship without a name, mate", @"Captain,

Hull inspection, as ordered. Frames on the drawing: fourteen. Frames in the hold: sixteen.

The two new ones are very well made. It must have thought we'd lost some."),
        ("Marker", Warden, @"It was asleep when we came.

There were two. This one would not leave the other.

We did not wake it. Walk softly."),
    };

    /// <summary>Notes that are gone. Saves in which somebody has read them still ask for them.</summary>
    public static readonly string[] Retired = { "Water", "Wall", "Road", "Cutters", "Welders", "Cave0", "Cave8", "Gully14", "Lowgate6", "Lowgate10", "Sea4", "Scene1", "Scene2", "Scene3", "Scene6", "Scene7", "Scene10", "Wreck1b", "Wreck3b" };

    static readonly Dictionary<string, (string sender, string text)> Known = Learn();

    static Dictionary<string, (string, string)> Learn()
    {
        var known = new Dictionary<string, (string, string)>();
        foreach (var (id, sender, text) in All) known.Add(id, (sender, text.Replace("\r", "")));
        return known;
    }

    public static IEnumerable<string> Ids => Known.Keys;

    public static (string sender, string text) Find(string id) => Known.TryGetValue(id, out var found) ? found : throw new ArgumentException($"nobody wrote {id}");
}
