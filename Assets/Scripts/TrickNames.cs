// Names for the moves that aren't in the trick database.
public static class TrickNames {
    // Up swipe = back wheels, down swipe = front wheels. Riding fakie follows the existing naming,
    // where a fakie Nollie is a "Switch Ollie", so a fakie nose manual is a "Switch Manual".
    public static string Manual(bool nose, bool fakie) {
        if (fakie) return nose ? "Switch Manual" : "Fakie Manual";
        return nose ? "Nose Manual" : "Manual";
    }

    // A flip done in the air after takeoff. resolvedName already carries Fakie/Switch.
    public static string Late(string resolvedName) {
        return "Late " + resolvedName;
    }
}
