namespace GearShortcuts;

/// <summary>The English names of skills, gear and items, by the numbers that a shortcut holds. From client 0.1.825a.</summary>
internal static class Names
{
    public static string Skill(int number) => Find(Skills, number) ?? "Skill";
    public static string Item(int category, int number) => (category >= 0 && category < Items.Length ? Find(Items[category], number) : null) ?? "Item";

    private static string? Find(string[] names, int number) => number >= 0 && number < names.Length && names[number] != "" ? names[number] : null;

    private static readonly string[] Skills = Split(
        "NOTHING|ATTACK|Data Drain|Drain Arc|2128 Drain|Drain Heart|Saber Dance|Tiger Claws|Staccatto|Flame Dance|Blazing Wheel|Twin Dragon" +
        "s|Red Flame|Flame Vortex|Dragon Rage|Orchid Dance|Splinter Slash|Gale of Swords|Orchid Strike|Wildflower|Typhoon Blade|Thunder Dan" +
        "ce|Thunder Coil|Lightning Rage|Storm Strike|Tempest Strike|Storm Rage|Dark Dance|Swirling Dark|Twin Darkness|Darkness Slash|Terror" +
        " Cyclone|Evil Twin|Cross Slash|Crack Beat|Revolver|Gan Slash|Gan Crack|Gan Revolver|GiGan Slash|GiGan Crack|Ganz Spiral|Rue Slash|" +
        "Rue Crack|Rue Revolver|GiRue Slash|GiRue Crack|Ruem Spiral|Vak Slash|Vak Crack|Vak Revolver|GiVak Slash|GiVak Crack|Vakz Spiral|An" +
        "i Slash|Ani Crack|Ani Revolver|GiAni Slash|GiAni Crack|Anid Spiral|Death Bringer|Hayabusa|Calamity|Sohgasho|Gan Smash|Danku|Gan Dr" +
        "ive|Gohryu|Gan Divider|Kyokushin|Ganz Maxima|Gohrai|Vak Smash|Karin|Vak Drive|Kannon|Vak Divider|Ohka|Vak Maxima|Garekka|Juk Smash" +
        "|Hirameki|Juk Drive|Kitsutsuki|Juk Divider|Karatakewari|Juka Maxima|Kamikusabi|Rai Smash|Raika|Rai Drive|Rairaku|Rai Divider|Murak" +
        "umo|Raio Maxima|Unyo no Tachi|Axel Pain|Triple Wield|Brandish|Gan Break|Gan Tornado|Gan Basher|GiGan Break|GiGan Rampage|Ganz Puni" +
        "sh|Rue Break|Rue Tornado|Rue Basher|GiRue Break|GiRue Rampage|Ruem Punish|Rai Break|Rai Tornado|Rai Basher|GiRai Break|GiRai Rampa" +
        "ge|Raio Punish|Ani Break|Ani Tornado|Ani Basher|GiAni Break|GiAni Rampage|Anid Punish|Triple Doom|Repulse Cage|Double Sweep|Rue Do" +
        "om|Rue Repulse|Rue Wipe|GiRue Doom|GiRue Vortext|Ruem Tempest|Vak Doom|Vak Repulse|Vak Wipe|GiVak Doom|GiVak Vortex|Vakz Tempest|J" +
        "uk Doom|Juk Repulse|Juk Wipe|GiJuk Doom|GiJuk Vortex|Juka Tempest|Rai Doom|Rai Repulse|Rai Wipe|GiRai Doom|GiRai Vortex|Raio Tempe" +
        "st|Repth|Ol Repth|Pha Repth|La Repth|Ola Repth|Phal Repth|Duk Lei|Suvi Lei|Dek Do|Miu Lei|Mumyn Lei|Ranki Lei|Maj Lei|Dek Corv|Dek" +
        " Vorv|Dek Torv|Dek Corma|Dek Vorma|Dek Torma|Dek Ganz|Dek Ruem|Dek Vakz|Dek Juka|Dek Raio|Dek Anid|Rig Saem|Rig Geam|Ap Do|Rip Tey" +
        "n|Rip Synk|Rip Maen|Ap Corv|Ap Vorv|Ap Torv|Ap Corma|Ap Vorma|Ap Torma|Ap Ganz|Ap Ruem|Ap Vakz|Ap Juka|Ap Raio|Ap Anid|Gan Don|GiG" +
        "an Don|OrGan Don|PhaGan Don|Gan Rom|MeGan Rom|OrGan Rom|PhaGan Rom|Gan Zot|GiGan Zot|OrGan Zot|PhaGan Zot|Yarthkins|Yarthkins Ch|Y" +
        "arthkins Rf|Yarthkins Pha|Rue Rom|MeRue Rom|OrRue Rom|PhaRue Rom|Rue Kruz|GiRue Kruz|MeRue Kruz|PhaRue Kruz|Rue Zot|MeRue Zot|LaRu" +
        "e Zot|PhaRue Zot|Merrows|Merrows Ch|Merrows Rf|Merrows Pha|Vak Don|GiVak Don|RaVak Don|PhaVak Don|Vak Rom|BiVak Rom|OrVak Rom|PhaV" +
        "ak Rom|Vak Kruz|GiVak Kruz|MeVak Kruz|PhaVak Kruz|Vulcan|Vulcan Ch|Vulcan Rf|Vulcan Pha|Juk Rom|BiJuk Rom|RaJuk Rom|PhaJuk Rom|Juk" +
        " Kruz|MeJuk Kruz|OrmJuk Kruz|PhaJuk Kruz|Juk Zot|RaJuk Zot|OrJuk Zot|PhaJuk Zot|Krake|Krake Ch|Krake Rf|Krake Pha|Rai Don|MeRai Do" +
        "n|GiRai Don|PhaRai Don|Rai Rom|GiRai Rom|MeRai Rom|PhaRai Rom|Rai Kruz|MeRai Kruz|OrmRai Kruz|PhaRai Kruz|Lanceor|Lanceor Ch|Lance" +
        "or Rf|Lanceor Pha|Ani Don|BiAni Don|OrbiAni Don|PhAni Don|Ani Kruz|MeAni Kruz|OrmeAni Kruz|PhAni Kruz|Ani Zot|MeAni Zot|OrmeAni Zo" +
        "t|PhAni Zot|Wryneck|Wryneck Ch|Wryneck Rf|Wryneck Pha|Meooow|Stuck?|Summon Goblin|More Goblins|Goblin King|King of Goblin|Para Rep" +
        "th|Rig Saem|Rig Geam|Ap Corv|Ap Vorv|Ap Torv|Ap Corma|Ap Vorma|Ap Torma|MinaGan Shido|MinaRue Shiku|MinaVak Garo|MinaJuk Shiku|Min" +
        "aRai Garo|MinaAni Gaso|MinaPao Rom|MinaPeru Kruz|MinaSepu Zot|MinaTepo Don|Mina Jia|Mina Musu|Mina Odo|Mina Noku|Mina Iru|Mina Yam" +
        "u|Mina Uji|Mina Magi|OrMinaGan Shido|OrMinaRue Shiku|OrMinaVak Garo|OrMinaJuk Shiku|OrMinaRai Garo|OrMinaAni Gaso|OminaPao Rom|Omi" +
        "naPeru Kruz|OminaSepu Zot|OminaTepo Don|Mina Jia Pha|Mina Musu Pha|Mina Odo Pha|Mina Noku Pha|Mina Iru Pha|Mina Yamu Pha|Mina Uji " +
        "Pha|Mina Magi Pha");

    private static readonly string[][] Items =
    [
        Split(
            "Amateur Blades|Steel Blades|Phantom Twin|Assassin|Spark Blades|Lath Blades|Fuse Blades|Shadow Blades|Cats Blades|Ronin Blades|Spel" +
            "l Blades|Bloody Twin|Sotetsu|Enou|Ryokugun|Raitei|Anshou|Masterblades|Hell's Gate|Dante's Blades|Shirogane|Kurogane|Yosetu & Fuyou" +
            "|Slayers|Homura|Tsumuji|Mikazuchi|Mukuro|Magatsu|Kyoura|Akatsuki|Bloody Blades|Rashou|Enja|Hachiyou|Raikoumaru|Ankokushiki|Profess" +
            "ional|Specter Blades|Kikoku|Shin|Rei|San|Stealth Blades|Kurenai|Saburo|Twin Mizuchi|Black Chapter|Dragon & Tiger|Kiki & Lala|Sorce" +
            "ry Swords|Diablo Blades|Suigetsu|Kaien|Mokuren|Raian|Baian|Miracle Twin|Tiger King|Sublimer|Spiral Edge|Blades of Bond|Moon Knife|" +
            "Lady Killers|Rusty Nails|Soul Blades|Gemini Soul|Vampire Blades|Kokoro|Hyakkidouran|Crimson Raid|Bom-Ba-Ye|Sin of Hades|Kai|Grizzl" +
            "y|Fishskin|Golden Yasha|Two Together|Prepare to Die|Sora's Blades|Nil & Despair|Last Betrayal"),
        Split(
            "Basic Sword|Brave Sword|Rondo|Mizuchi|Gakaku|Strange Blade|Executioner|Unicorn|Corpse|Oval Sword|Grunty's Sword|Fugaku|Ensui|Komur" +
            "a|Souleater|Singing Blade|Dogman's Sword|Steelblade|Glitter|Seal|Patriot|Siegfried|Heaven & Earth|Lake & Sea|Fire & Sky|Comet Blad" +
            "e|Demon Killer|6-Sider|7 Stars|Lion|Menhir Sword|Matoi|Nataku|Soujin|Bloody Pain|Tenkafuubu|Phantom|Rising Sun|Oberon|Banned|Pegas" +
            "us Comet|Seventh Seal|Fair Soul|Stream Sword|Honour's Breath|Scarlet Cross|Godslayer|Needle|Shichiyou|Exodus|Cheater|Saturn Sword|" +
            "Mercury Sword|Mars Sword|Phantom Pain|Skysweeper|Rugrats Nights|Spector|Jormungand|Eternity|8 Phase Sword|Ends of Earth|Guillotine" +
            "|Heavenly Sword|Fantasm|Bureido|Phoenix's Wing|Chaos Sword|SWORD|Phoenix's Fire|Gimme Life|Maniac Sword|Bear's Sword|SK's Sword|So" +
            "rrow|Junk Sword"),
        Split(
            "Adventurer|Kikuichimonji|Earth Sword|Curing Sword|Flamberge|Green Sword|Stun Sword|Slayer|Nodachi|Defense Sword|Magnifier|Shanato|" +
            "Absorber|Byakuen|Shidan|Raijin|Sharp Blade|Spider|Sun Fang One|Devil|Claymore|Kikujyumonji|Earthian Sword|Life Sword|Flame Sword|D" +
            "ryad's Sword|Light Giver|Pain Giver|Horse|Blessed Blade|Soul Linker|Crusher|Steeler|Hien|Karin|Raimei|Sonic Blade|Shark|Sun Fang F" +
            "ive|Ghost|High Forger|Kikuhyakumonji|Rock'n Roll|Peace Blade|Corona Blade|Forest Sword|Plasma Blade|Executer|Jitachi|Dispeller|Smi" +
            "ling Blade|Nuker|Avenger|Byakuen Custom|Flower|Sishito|Godspeed|Narukiyou|Sun Fang Zero|Vajra|Grim Sword|Kikusenmonji|Earthbreaker" +
            "|Nightingale|Honokagutuchi|Azure Blade|Heavy Tempest|ller|Servant|Guardian Blade|Claimh Solais|Stonegod Sword|Sword of Gain|Phoeni" +
            "x|Asura|Thunder|Excalibur|Onifork|The Sun Fang|Tsugari|Kotetsu Sword|Spark Sword|Demonic Sword|Tonosama Sword|Katana|Large Steel S" +
            "word|Sakabatou|Laevateinn|Shikisokuzeku|Forsaken Light|Blade 3000|Five Stars|Dreams of Yore|Made in Heaven|Mimiru's Sword|Mieuchi|" +
            "Benevolence"),
        Split(
            "Hatchet|Short Swing|Battler|Water Axe|Flame Axe|Wind Axe|Thunder|Midnite|Razor Axe|Bronze Axe|Cursed Axe|Earth Axe|Water God Axe|B" +
            "loody Axe|Bandit's Axe|Charged Axe|Darkness Axe|Master's Axe|Papillon Axe|Devil's Axe|Handyman's Axe|Full Swing|Drought Axe|Brook " +
            "Axe|Vitality Axe|Sinner's Axe|Overloaded|Darkness|Golden Mean|New Scythe|Sorcery's Axe|Quake|Dragon Axe|Splatter Axe|Axe of Mobs|V" +
            "ortex Axe|Alien Axe|Artisan Axe|Fairy Axe|Dark God's Axe|Lumberjack|Over Swing|Desert Axe|Liquid Axe|Vibrant Blade|Brute's Axe|Sho" +
            "ck Axe|Black Axe|Plasma Axe|Miracle Axe|Malice's Axe|Gaia's Axe|Neptune|Vampire Axe|Crazy Axe|Lightning Axe|Dimension|Maestro Axe|" +
            "Angel Axe|Missing Axe|Golden Axe|Silver Axe|Meteor Axe|White Axe|Giant Hill|8 Key Guardian|Axe Bomber|Hell's Herald|Key Axe|Tri-Ti" +
            "ps|T-Dad|Watcher|Subaru's Axe|Exhaustion|Yeah Piros!|Fate Encounter"),
        Split(
            "Spear|Lancer|Relief Lance|Water Spear|Fire Spear|Wooden Spear|Electric Spear|Glaive|Gold Spear|Nihonmaru|Spear of Spell|Bloody Lan" +
            "ce|Merman Spear|Lavaman Spear|Treeman Spear|Stormer Spear|Berserk Spear|Sleipnir|Fairy Spear|Fiend Spear|Copper Lance|Steel Spear|" +
            "Tranqui Lance|River Spear|Flame Spear|Globe Spear|Blitz Spear|Knight Glaive|Adamant Lance|Super Spear|Mage Spear|Dhampir Lance|Fox" +
            " Spear|Blazing Spear|Treebeam Spear|Flash Spear|Insane Spear|Dragnir|Erling's Spear|Demon Spear|Sacred Spear|Damascus Spear|Happin" +
            "ess|Aqua Spear|Volcanic Spear|Forest Spear|Thunder Spear|Kaiser Glaive|Golden Dragon|Awful Spear|Spear of Curse|Demon Lance|Riverg" +
            "od Spear|Hellfire Spear|Primal Spear|Plasma Lance|Madlance|Gungnir|Spirit Lance|Ultimate Spear|Marine Spear|Eternal Victor|Amazon " +
            "Spear|Million Dollar Spear|Jishuwen|Scarlet Autumn|Valhalberd|Super Wufei|Minerva|Last Tears|Spear Core MK3|Crim's Spear|Go-in-Cir" +
            "cles|Bloodless"),
        Split(
            "Cypress Wand|Iron Rod|Earth Wand|Water Wand|Fire Wand|Air Wand|Electric Wand|Ebony Wand|Wand of Wisdom|Basho Wand|Diabolic Wand|Ea" +
            "rth Rod|Rod of the Sea|Inferno Wand|Cedar Wand|Wand of Storms|Adian's Rod|Almighty Wand|Groovy Stick|Starstorm Wand|Spiral Wand|Si" +
            "lver Rod|Muddy Rod|Bubble Rod|Flaming Rod|Dark Green Rod|Bolt Rod|Nerd Staff|Revelation|Treasure Wand|Witch's Wand|Gaia's Staff|Oc" +
            "ean's Rod|Firedrake Bone|Rod of Gales|Stormlord Rod|Apocalypse Rod|Tenami|Moonstruck|Cosmic Staff|Oak Staff|Crystal Rod|Earth Staf" +
            "f|Cygnus Rod|Burning Brand|Hag's Wand|Stun Rod|Negation Wand|Wand of Truth|Dharma Wand|Witch's Stick|Ishtar Wand|Commandments|Megi" +
            "ddo Wand|Wand of Dreams|Awful Stun Rod|Master Asia|Shinto Dream|Caduceus Rod|Staff of Truth|Expert Wand|Nautilus Wand|Flaming Wand" +
            "|8 Wise Men|Dark History|Rod of Pattern|Jester's Wand|Banyuinryoku|Great Elite|Heh Heh Heh|Yoshida (26)|Silent Bomber|Tsukasa's Wa" +
            "nd|BT's Wand|Shy Staff|Wand Wannabe|Ludicrous Staff"),
        Split(
            "Bandana|Steel Cap|Cougar Bandana|Racoon Earcap|Newt Necklace|Scarab Earring|Thunder Torque|Bat Earrings|Gold Necklace|War Headband" +
            "|Imp Earrings|Dragon Crest|Fox Crest|Wolf Crest|Owl Crest|Rat Crest|Raven Crest|Blade's Chain|Angel Chain|Golden Crown|Nomad's Hoo" +
            "d|Guard Cap|Hunter's Hood|Ice Hunter Cap|Fire Dance Hat|Peasant's Cap|Lightning Cap|Darkness Hood|Golden Turban|Infantry Cap|Demon" +
            "'s Cap|Eagle Hood|Ice Tiger Hood|Fire Lion Hood|Cave Bear Hood|Giraffe Hood|Night Ape Hood|Matador Hood|Angel's Cap|Fallen Pope|He" +
            "ad Gear|Face Guard|Mountain Helm|Ice Helm|Fire Helm|Forester Helm|Stormlord Helm|Midnight Helm|Golden Helm|Samurai Helm|Devil Helm" +
            "|Rock Dragon|Ice Dragon|Fire Dragon|Spirit Dragon|Thunder Dragon|Dark Dragon|Mercenary Mask|Angel Helm|Usurper Helm|Ceramic Helm|B" +
            "ent Glasses|Lady's Cap|Cats Hat"),
        Split(
            "Leather Coat|Noble Cloak|Hiking Gear|Winter Coat|Fireman's Coat|Lincoln Green|Thunder Cloak|Demon Cloak|Saint Cross|Blood Suit|Pri" +
            "est's Stole|Tribal Robes|Flowing Robes|Blazing Robes|Airy Robes|Thunder Robes|Magus Robes|Sublime Stole|Celestial Robe|Shadow Robe" +
            "s|Leather Armour|Ring Mail|Wyrm Hide|Wyrm Scale|Firedrake Mail|Holy Tree Mail|Quakebeast Fur|Bone Armour|Linen Cuirass|Bandit Mail" +
            "|Segmentart|Jasper Hauberk|Frost Hauberk|Blaze Hauberk|Spirit Hauberk|Storm Hauberk|Ebony Hauberk|Killer Hauberk|Able Lamellar|Dem" +
            "on Mail|Brigandine|Plate Armour|Grand Armour|Frost Armour|Blaze Armour|Spirit Armor|Thunder Armor|Ebony Armour|Kris Armour|Masamun" +
            "e Armour|Armour of Hell|Earth Beast|Water Beast|Fire Beast|Tree Beast|Thunder Beast|Dark Beast|Paladin Mail|Ragaraja Mail|Omega Gu" +
            "ard|Kagayuzen|Lady's Mail|Cats Mail"),
        Split(
            "Wrist Band|Silver Bracer|Fossil Bracer|Frost Bracer|Fire Bracer|Air Bracer|Storm Bracer|Jet Bracer|Protect Ring|Able Ring|Geist Ri" +
            "ng|Rock Guard|Briny Guard|Charred Guard|Hunting Guard|Ion Guard|Shadow Guard|War God Guard|Sacred Guard|Uber Guard|Leather Gloves|" +
            "Silver Gloves|Miner's Gloves|Fishing Gloves|Smith's Gloves|Forest Gloves|Thunder Gloves|Gloves of Dark|Bouncer Gloves|Able Gloves|" +
            "Drain Gloves|Hammer Gloves|Ocean Gloves|Inferno Gloves|Sonic Gloves|Shield Gloves|Jet Gloves|Bladed Gloves|Divine Gloves|Hades Glo" +
            "ves|Rusted Hands|Silver Hands|Hands of Earth|Hands of Water|Hands of Fire|Hands of Wood|Hands of Storm|Hands of Ebony|Hands of Ron" +
            "in|Able Hands|Cursed Hands|Gaia Hands|Aqua Hands|Fire Hands|Sprite Hands|Electric Hands|Midnight Hands|Master's Hands|Divine Hands" +
            "|Demon's Hands|Lady's Gloves|Cats Gloves"),
        Split(
            "Sandals|Leg Mail|Ceramic Anklet|Frost Anklet|Iron Anklet|Oak Anklet|Thunder Anklet|Ninja Anklet|Greave Sticker|Ivory Greaves|Devil" +
            " Greaves|Stone Greaves|Sea Greaves|Lava Greaves|Oaken Greaves|Storm Greaves|Ebony Greaves|Alert Greaves|Greaves of Awe|Denial Grea" +
            "ves|Safety Shoes|Jungle Boots|Mountain Boots|Snow Panther|Fire Lizard|Ranger's Boots|Thunder Boots|Ninja Socks|Deluxe Boots|Powere" +
            "d Boots|Osorezan Socks|Stone Solleret|Frost Solleret|Blaze Solleret|Oaken Solleret|Storm Solleret|Night Solleret|Guard Solleret|Ma" +
            "gus Solleret|Ultra Solleret|Used Greaves|Leather Legs|Mountain Guard|Aqua Guard|Flare Guard|Green Guard|Electric Guard|Benkei's Gu" +
            "ard|Spiked Guard|Rare Greaves|Magic Leg Mail|Imp's Leg Mail|Ice Leg Mail|Flame Leg Mail|Oaken Leg Mail|Storm Leg Mail|Ebony Leg Ma" +
            "il|Lone Leg Mail|Alien Leg Mail|Ultra Leg Mail|Lucky Shoes|Lady's Shoes|Cats Boots"),
        Split(
            "Health Drink|Healing Potion|Healing Elixir|Antidote|Restorative|Resurrect|Warrior Blood|Knight Blood|Hunter Blood|Hermit Blood|Bea" +
            "st Blood|Wizard Blood|Well Water|Pure Water|Burning Oil|Holy Sap|Sports Drink|Cooked Bile|Mage's Soul|Artisan's Soul|Emperor's Sou" +
            "l|Noble Wine|Risky Coffee|Recovery Drink"),
        Split(
            "Raining Rocks|Raging Earth|Stone Storm|Gaia's Spell|Meteor Strike|Cosmic Truth|Ice Storm|Ice Flow|Ice Strike|Cygnus|Absolute Zero|" +
            "Permafrost|Fire Tempest|Meteor Swarm|Flame Blast|Fireball Storm|Hellstorm|Inferno Strike|Green Gale|Gale Breath|Leafblight|Wood Sp" +
            "rite|Jungle Rage|Forest of Fear|Lightning Bolt|Plasma Storm|Ion Strike|Raging Plasma|Thunderbolt|Plasma Gale|Nightblight|Dark Nigh" +
            "t|Dark Traitor|Chaos Spell|Nightfear|Nightshade|The Death|The Hanged Man|The Lovers|The Moon|The Fool|The Devil|Warrior's Bane|Kni" +
            "ght's Bane|Hunter's Bane|Hermit's Bane|Beast's Bane|Wizard's Bane|Stonebane|Waterbane|Firebane|Treebane|Lightbane|Nightbane|Health" +
            " Charm|Soul Charm|Speed Charm|Light Cross|Hale Cross|Divine Cross|Summon Earth|Summon Water|Summon Fire|Summon Wood|Summon Thunder" +
            "|Summon Night|Stonecall|Aquacall|Infernocall|Greencall|Thundercall|Nightcall"),
        Split(
            "Fortune Wire|Sprite Ocarina|Fairy's Orb"),
        Split(
            "Grunty Doll|Rainbow Card|Yellow Candy|Chinese Food|3-Floor-Tower|Doll Amulet|Magnolia Miso|Scent of Gero|Boxed Lunch|Field's Deed|" +
            "Rouge Fragment|Maiden's Plot|Christmas Card|Ice Bar"),
        Split(
            "Virus Core A|Virus Core B|Virus Core C|Virus Core D|Virus Core E|Virus Core F|Virus Core G|Virus Core H|Virus Core I|Virus Core J|" +
            "Virus Core K|Virus Core L|Virus Core M|Virus Core N|Virus Core O|Virus Core P|Virus Core Q|Virus Core R|Virus Core S|Virus Core T|" +
            "Virus Core U|Virus Core V|Virus Core W|Virus Core X|Virus Core Y|Virus Core Z|Golden Egg|Grunt Mints|Twilight Onion|Snakey Cactus|" +
            "Oh No Melon|Cordyceps|White Cherry|Root Vegetable|La Pumpkin|Mushroom|Mandragora|Piney Apple|Immature Egg|Bear Cat Egg|Invisible E" +
            "gg|Bloody Egg|Grunty Flute|Guild's Seal|Item Dictionary|Monster List|Gold Coin|Silver Coin|Bronze Coin|Proof of Justice|Kite's Kit" +
            "e|Sugared Red Beans|Luxury Chocolate|Balmung's Sake Cup|Wish Tanzaku|Autographed Paper|Mouse Pad|Natsume's Headband|Rena's Card|Ex" +
            "orcism Bell|New Year's Soba|Santa Grunty Idol"),
    ];

    private static string[] Split(string names) => names.Split('|');
}
