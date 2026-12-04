using System.Collections;
using UnityEngine;

public enum LoreEntry { PaintingRegrowth, PaintingDeath, BooksMedicine, BooksFuneraryRites, OldLetter }

// All the written dialogue from the design doc, in one place. Edit the text here.
// Every method is a coroutine: run it with   yield return Conversations.TownArrival();
public static class Conversations
{
    private static IEnumerator Know(string t) { return GameUI.Say(Who.Knowledge, t); }
    private static IEnumerator Rowan(string t) { return GameUI.Say(Who.Rowan, t); }
    private static IEnumerator Osseon(string t) { return GameUI.Say(Who.Osseon, t); }
    private static IEnumerator Mycena(string t) { return GameUI.Say(Who.Mycena, t); }
    private static IEnumerator Ascleria(string t) { return GameUI.Say(Who.Ascleria, t); }
    private static IEnumerator Altus(string t) { return GameUI.Say(Who.Altus, t); }

    // ------------------------------------------------------------------ temple lore items (spoken by Knowledge)

    public static string[] LoreLines(LoreEntry entry)
    {
        switch (entry)
        {
            case LoreEntry.PaintingRegrowth:
                return new[]
                {
                    "A painting of someone you do not recognise.",
                    "This was once much brighter, but time has faded the color. However, it was painted well, and you swear those flowers are alive...",
                    "Someone has scratched out the eyes of the central figure. It feels deliberate."
                };
            case LoreEntry.PaintingDeath:
                return new[]
                {
                    "A painting of someone you do not recognise.",
                    "You cannot tell if this figure had no eyes to begin with, or if their face was painted over.",
                    "They do not have an expression, but they seem...calm?"
                };
            case LoreEntry.BooksMedicine:
                return new[]
                {
                    "Some old books are scattered here.",
                    "These ones appear to be about treating disease.",
                    "...",
                    "You think you both know what disease is."
                };
            case LoreEntry.BooksFuneraryRites:
                return new[]
                {
                    "Some old books are scattered here.",
                    "These ones appear to be about death, and what to do with someone's body after it.",
                    "The customs of this land dictate that the body must be buried shallow in a place with vegetation, so that the plants and fungi may return it to the earth.",
                    "The book says that families will often have gardens dedicated to burials, decorated with beautiful flowers."
                };
            case LoreEntry.OldLetter:
                return new[]
                {
                    "There's a letter here, addressed to someone named \"High Priest Sylvian\" by someone named...\"High Scholar Alvis Evermore\"",
                    "The name is not familiar to you. You have never heard that name. You will stay away from that name.",
                    "The letter details a shipment of books on medicine for the benefit of the temple.",
                    "It's mundane, stop looking at it!"
                };
        }
        return new string[0];
    }

    // ------------------------------------------------------------------ after Nona falls (in the arena)

    public static IEnumerator RowanFirstMeeting()
    {
        yield return Know("Someone approaches, keeping a careful distance. An old man. He stops beside Nona's body.");
        yield return Rowan("...");
        yield return Rowan("She's...");
        yield return Rowan("Really dead?");
        yield return Rowan("That's- that's not supposed to be possible.");
        yield return Rowan("...");
        yield return Rowan("Who are you two?");

        yield return GameUI.Ask("Introduce yourselves.");

        yield return Mycena("Well, I'm Mycena!");
        yield return Osseon("And I'm Osseon.");
        yield return Mycena("We just woke up in that temple south of here. What's your name?");
        yield return Osseon("Who was this woman? Did you know her?");
        yield return Mycena("Oh, I hope we didn't do anything bad! She just attacked us out of nowhere! She didn't stop, and she didn't look like she would listen to anything we said either...");
        yield return Mycena("Her eyes...why did they look like that?");

        yield return Rowan("What have you two been doing for the past seven years?");
        yield return Mycena("Well, like I said, we just woke up!");
        yield return Rowan("You have... no recollection of your life?");
        yield return Osseon("This is what we try to investigate, elder. We have no information, only our names.");

       
        yield return Osseon("I have come to the conclusion that things do not seem to be dying or growing properly.");
        yield return Osseon("Plants wilt and do not recover, the things we fight appear to already be severely injured, so on and so forth.");
        

        yield return Rowan("Well, you're on the right track, kid. Oh, trust me, I'll explain everything.");
        yield return Rowan("But first, you have to come into the town. It isn't safe out here, I'm sure you're aware!");
        yield return GameUI.Close();
    }

    // ------------------------------------------------------------------ first moments in town

    public static IEnumerator TownArrival()
    {
        yield return Mycena("Osseon.");
        yield return Mycena("Do you... know what to do?");

        yield return Osseon("Well, first we should probably get some food and water. Basic necessities.");
        yield return Osseon("Shelter would also be good-");

        yield return Mycena("Yes, yes, but think about it!");
        yield return Mycena("How do you know these things?");
        yield return Mycena("I don't know anything about this world. I don't know who these people are! I don't know what this place is!");
        yield return Mycena("But I know what basic necessities are. It feels like I know what I need to survive. I know what food is, what injury and death are, I know how to heal- HOW?");

        yield return Osseon("Now that you mention it...");
        yield return Osseon("I don't remember learning how to fight, how to kill.");
        yield return Osseon("But it feels like I've always known.");

        yield return Mycena("EXACTLY!");
        yield return Mycena("WHAT is happening?");
        yield return Mycena("These people look so famished, they look so tired.");
        yield return Mycena("I want to help them, but I don't know how! I don't know what happened to them!");
        yield return Mycena("I know this isn't normal. The people are supposed to be happier, these plants are supposed to be green and vibrant, the animals shouldn't be rabidly attacking people like this!");
        yield return Mycena("It's wrong, it's all so wrong, but I don't know how I know that!");
        yield return Mycena("The same way I know you, but your face is new to me!");

        yield return Know("Osseon, you take Mycena's hands in your own.");
        yield return Know("There is something familiar about that gesture that you cannot pin down.");

        yield return Osseon("Alright! Listen. Listen to me.");
        yield return Osseon("We're going to start at the basics.");
        yield return Osseon("We'll get some food and water. Perhaps a place to rest.");
        yield return Osseon("And then, we'll try to figure out what's happening.");
        yield return Osseon("Whatever situation we're in, there has to be a reason for this.");
        yield return Osseon("And we will figure it out. Together.");

        yield return Mycena("...");
        yield return Mycena("Alright.");
        yield return Mycena("The elder seems nice.");
        yield return Mycena("Can we go talk to him?");
        yield return GameUI.Close();
    }

    // ------------------------------------------------------------------ talking to Rowan in town

    public static IEnumerator RowanSecondTalk()
    {
        yield return Rowan("Ah! Welcome! Welcome to our little town.");
        yield return Rowan("My name is Rowan. I am the elder of this town, which means you can come to me if you need anything.");
        yield return Rowan("I know everyone here, and, if you asked them, they'll tell you I'm their leader, but I REALLY don't think that's the case.");

        yield return Mycena("Hello! We're new here, and I think we're also basically new to everything, considering we don't really know much.");
        yield return Osseon("Elder, what do you know about the trouble that plagues this world? Due to our lack of memory, we are unfortunately quite behind on current events.");

        yield return Rowan("No memory at all...");
        yield return Rowan("I assume you two have no idea what the Stagnation is?");
        yield return Mycena("Well, I know what the word means, but you say it like it's something else.");
        yield return Rowan("Indeed, it is.");
        yield return Rowan("Seven years ago, the stagnation completely changed life for everyone.");
        yield return Rowan("Things stopped growing. Things stopped dying. And their respective gods, those we know as Death and Regrowth, stopped responding to our pleas.");
        yield return Rowan("As you would imagine, this was horrific.");
        yield return Rowan("Farms shut down since crops wouldn't grow. People couldn't heal from illness or injury, and those affected were doomed to never succumb to death.");
        yield return Rowan("Many, many people have been...not killed, but put out of commission anyways. Whether you die or not, there's only so much a body can take before death is the only logical next step.");
        yield return Rowan("Essentially, it's an apocalypse that never lets up.");
        yield return Rowan("Which is why I'm so confused as to why...");

        yield return GameUI.Ask("We can kill things?", "We can heal?");

        yield return Rowan("Yes, exactly. From what I saw of your fight earlier, you two seem to have abilities that were usually given to priests of Death and Regrowth, even though all those priests lost their magics as a result of the stagnation.");
        yield return Rowan("Now, you two confuse me, certainly, but I'm old, and I can see a blessing when it... uh...");
        yield return Rowan("Turns up to the city gates and finally gives an old friend an honorable death?");
        yield return Mycena("That woman was your friend?");
        yield return Rowan("Indeed, her name was Nona!");
        yield return Rowan("She was a sweetheart, once.");
        yield return Rowan("Actually, she was the mayor before I had to step up.");
        yield return Rowan("She tried to negotiate with some apostles of Destruction who were planning to lay waste to our city.");
        yield return Rowan("As they do.");
        yield return Rowan("This was at the beginning of the stagnation, and, well...");
        yield return Rowan("Things didn't go well for her.");
        yield return Rowan("In fact, she was one of the first people in our town to fall to the weird effects of the stagnation.");
        yield return Rowan("She wasn't horribly injured, but they stole her food and supplies, and she...");
        yield return Rowan("Well, she turned into what we have very creatively begun calling starvers.");
        yield return Rowan("Actually, did the apostles of knowledge loan us that word? Perhaps.");
        yield return Rowan("They're driven mad by starvation, and will attack anything that moves.");
        yield return Rowan("Poor Nona's been patrolling our city walls for ages now. She probably still somewhat recognizes this place.");
        yield return Rowan("Well, recognized.");
        yield return Rowan("Gods, it's been so long since that's happened.");
        yield return Mycena("Well, that explains the cannibalistic rage, I suppose.");
        yield return Rowan("As it stands, you've done us a great service.");
        yield return Rowan("Do you two need anything? Unfortunately, we don't have much to our name, but I'll do my best.");

        yield return GameUI.Ask("Is there anyone who may have more information about the dead gods?");

        yield return Rowan("Hey, we don't know that they're dead!");
        yield return Rowan("...");
        yield return Rowan("Unfortunately, the main priesthood of the duality left sometime back. They were stationed in the temple outside the city, which I think must be the ruin you two came from.");
        yield return Rowan("I'm really the only one left.");
        yield return Mycena("You were a priest?");
        yield return Rowan("I was a farmer. I'm a priest of the duality by default.");
        yield return Rowan("Unfortunately, I don't think I have much to contribute that isn't intuitive.");
        yield return Rowan("The Gods of death and Regrowth are very widely revered, and, uh...");
        yield return Rowan("Man, I've never had to explain them.");
        yield return Rowan("One represents death, the end of life. The other represents growth and recovery. Life blossoming from what death leaves behind.");
        yield return Rowan("They exist in a cycle: life feeds into death, and death comes for every living thing.");
        yield return Rowan("As the people in the temple would say,");
        yield return Rowan("When Death plucks the souls from the bodies of the living, Regrowth is their ever-watchful shadow, inspecting the materials for their next piece of art.");
        yield return Rowan("When Regrowth paints life upon the earth, Death gives critique.");
        yield return Rowan("It's a fancy way of putting it, but I like it. It makes sense.");
        yield return Rowan("I'm a farmer, so I was dependent on them for the cycle of my crops.");

        yield return GameUI.Ask("Is there anything else we can do to help?");

        yield return Rowan("Well, I hesitate to ask more of you. You have already done us a great service.");
        yield return Rowan("But... the people would hate me if I didn't ask.");
        yield return Rowan("You are, of course, welcome to stay here for as long as you want. We have land to spare, but not much in the way of food.");
        yield return Rowan("But, if you really want to help...");
        yield return Rowan("How much do you two know about farming? About growing things?");
        yield return Mycena("It comes to me intuitively!");
        yield return Rowan("Good, that does align with what I know of the priests of regrowth.");
        yield return Rowan("Well, if you know how to grow things, and given that your friend here can kill things, as we established...");
        yield return Rowan("The best way to help us would be to restart our farms.");
        yield return Rowan("We've been in a state of famine since the Stagnation hit, you see. We had stocked up for war, so we had enough rations to last us for a while.");
        yield return Rowan("But we're running short, and unfortunately, you do appear to be the only two people capable of running a farm.");
        yield return Rowan("So, what do you say? We can give you the old farmhouse, it's large and well-furnished. I can show you guys around farming, and well...");
        yield return Rowan("If we started growing things again, it would bring a lot of hope to our people.");
        yield return Rowan("And also just general health. The vitamin deficiencies are starting to creep in.");
        yield return Mycena("Of course! If it helps the people to be less sad.");
        yield return Osseon("We appreciate the shelter and the guidance, elder. We will need it.");

        yield return Know("And so the two of you found a place to belong, for now.");
        yield return GameUI.Close();
    }

    public static IEnumerator RowanRepeat()
    {
        yield return Rowan("Take your time, you two. The farm isn't going anywhere. Neither, I suppose, are we.");
        yield return GameUI.Close();
    }

    // ------------------------------------------------------------------ Ascleria and Altus

    public static IEnumerator SiblingsTalk()
    {
        yield return Ascleria("Oh, hello hello! New faces! Been a while since that's happened.");
        yield return Ascleria("Actually, good timing. Say, strangers, are you busy, or would you be willing to help me with something?");

        yield return GameUI.Ask("Of course!", "No, we're busy.");
        if (GameUI.Picked == 1)
        {
            yield return GameUI.Close();
            yield break;
        }

        yield return Ascleria("Wonderful! Say, Altus and I think we found something interesting under this rock here.");
        yield return Ascleria("Unfortunately, it's rather stuck. We need more manpower. You think you could help us pull it out?");

        yield return GameUI.Ask("Give us the signal, we'll help you pull!");

        yield return Ascleria("Nice!");
        yield return Ascleria("On the count of three!");
        yield return Ascleria("One! Two! Three!");

        yield return Know("All four of you pull at the boulder. The amount of force is unprecedented, and Altus staggers backward, losing their balance and falling backwards onto the ground.");

        yield return Altus("Good gods above, that hurts!");
        yield return Altus("Thank goodness that fall didn't break any skin, but that will certainly leave a bruise.");
        yield return Altus("Ascleria, you need to stop roping me into things like this...");
        yield return Altus("These elbows will never heal now!");

        yield return Mycena("Oh, I can help with that!");
        yield return Altus("Oh? New techniques?");
        yield return Altus("Well, I'm sure Ascleria will be interested in whatever method you have to help.");
        yield return Altus("She's a doctor, you know!");
        yield return Ascleria("Was.");
        yield return Altus("I'd argue you still are, sister! We do what we can in these circumstances.");
        yield return Mycena("No, I mean, show me your elbow. I can genuinely help!");
        yield return Altus("Oh, sure. Try your worst, kid!");

        yield return Know("You take Altus's hands in yours, and they look at you, slightly bemused.");
        yield return Know("They were right: the skin has not been broken, but you can sense the broken blood vessels. In addition, you see a mildly strained ankle, and a few superficial cuts on their face.");
        yield return Know("That same power travels through you, and you are accustomed to it now.");
        yield return Know("You feel their body mend as you direct this power through them.");

        yield return Altus("...");
        yield return Altus("...");
        yield return Altus("WHAT");

        yield return Know("They feel their elbows, squeezing them to try and find any sign of pain. Then, they put their weight on the injured ankle, stand on it, and hop around.");

        yield return Ascleria("Altus, stop, you'll injure it further-");
        yield return Altus("The pain is gone! How in the world did you manage to do that?");
        yield return Mycena("I can heal people properly. I told you to let me try.");
        yield return Ascleria("Gone, gone? As in, healed, gone?");
        yield return Altus("Yes! My ankle's fine, my elbows are fine!");
        yield return Altus("How did you manage to do that? Is the world finally back to normal?");
        yield return Osseon("No, not that fast. Yes, we hold the power of the dead gods, but we aren't sure why.");
        yield return Altus("Fascinating. Fascinating!");
        yield return Ascleria("Perhaps, then, there is hope?");
        yield return Ascleria("I will keep an eye on my own magic, that which I lost.");
        yield return Ascleria("Perhaps the world is starting to heal.");
        yield return GameUI.Close();
    }

    public static IEnumerator SiblingsRepeat()
    {
        yield return Altus("Still not a single twinge! Ascleria, I may never forgive you for being right about this rock.");
        yield return Ascleria("I said nothing!");
        yield return GameUI.Close();
    }
}
