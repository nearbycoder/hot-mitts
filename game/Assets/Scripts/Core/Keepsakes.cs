namespace HotMitts
{
    /// <summary>Treasures frozen into the ice. Each one has an effect for good. The order is part of the save file.</summary>
    public enum K { SnowGlobe, Skate, Bell, Horseshoe, Duck, Watch, Spoon, Teapot, Soldier, Kite, MusicBox, Jam, Marble, Gnome, Harmonica, Sock, Lantern, Whisk, Count }

    public static class Keepsakes
    {
        public record Info(K Id, string Model, string Name, string Effect)
        {
            /// <summary>The effect, with the key, the pad or the button on the screen that is in use.</summary>
            public string Told => Effect.Replace("press T", Controls.Now switch { Controls.Kind.Touch => "tap the little house", Controls.Kind.Pad => "press down on the d-pad", _ => "press " + Controls.Key(Act.Home) });
        }

        public static readonly Info[] All =
        {
            new(K.SnowGlobe, "snow_globe", "Snow Globe", "Home is never far: press T to float back to the hearth."),
            new(K.Skate, "skate", "Left Skate", "You run a little faster."),
            new(K.Bell, "bell", "Brass Bell", "A free Toastie joins you."),
            new(K.Horseshoe, "horseshoe", "Lucky Horseshoe", "One block in ten gives triple chips."),
            new(K.Duck, "duck", "Wind-up Duck", "A free Cuppa joins you."),
            new(K.Watch, "watch", "Pocket Watch", "All your tricks are ready 4 seconds sooner."),
            new(K.Spoon, "spoon", "Good Spoon", "The Kettle gives one extra puff with every batch."),
            new(K.Teapot, "teapot", "Blue Teapot", "Cuppas carry twice as much."),
            new(K.Soldier, "soldier", "Tin Soldier", "Toasties hit 4 % harder for every patch on your quilt."),
            new(K.Kite, "kite", "Red Kite", "You float further with the dandelion, and it is ready at once."),
            new(K.MusicBox, "music_box", "Music Box", "Helpers move faster."),
            new(K.Jam, "jam", "Jam Jar", "Chips stick: you can carry twice as many."),
            new(K.Marble, "marble", "Marble", "Cracks jump to two more blocks."),
            new(K.Gnome, "gnome", "Garden Gnome", "A free Picnic joins you."),
            new(K.Harmonica, "harmonica", "Harmonica", "A hug wakes every helper nearby."),
            new(K.Sock, "sock", "Wool Sock", "One more coal of warmth."),
            new(K.Lantern, "lantern", "Lantern", "You breathe easier and recover faster."),
            new(K.Whisk, "whisk", "Grandma's Whisk", "Punch 3 % harder for every patch on your quilt."),
        };
    }
}
