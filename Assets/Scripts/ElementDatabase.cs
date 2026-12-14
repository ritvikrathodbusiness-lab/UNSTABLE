using UnityEngine;

public static class ElementDatabase
{
    // Arrays for the first 20 elements
    private static string[] names = {
        "Unknown", "Hydrogen", "Helium", "Lithium", "Beryllium", "Boron", 
        "Carbon", "Nitrogen", "Oxygen", "Fluorine", "Neon", 
        "Sodium", "Magnesium", "Aluminium", "Silicon", "Phosphorus", 
        "Sulfur", "Chlorine", "Argon", "Potassium", "Calcium"
    };

    private static string[] symbols = {
        "?", "H", "He", "Li", "Be", "B", "C", "N", "O", "F", "Ne",
        "Na", "Mg", "Al", "Si", "P", "S", "Cl", "Ar", "K", "Ca"
    };

    public static string GetName(int atomicNumber)
    {
        if (atomicNumber < 0 || atomicNumber >= names.Length) return "Unstable Mass";
        return names[atomicNumber];
    }

    public static string GetSymbol(int atomicNumber)
    {
        if (atomicNumber < 0 || atomicNumber >= symbols.Length) return "??";
        return symbols[atomicNumber];
    }
}