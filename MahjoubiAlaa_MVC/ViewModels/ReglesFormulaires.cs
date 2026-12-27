namespace MahjoubiAlaa_MVC.ViewModels;

// Expressions utilisables à la fois par DataAnnotations et par la validation MVC du navigateur.
internal static class ReglesFormulaires
{
    public const string Telephone = @"^\+?(?:[0-9][ .-]?){7,14}[0-9]$";
    public const string AideTelephone = "Saisissez de 8 à 15 chiffres, par exemple 06 12 34 56 78 ou +212 612345678.";
    public const string MotDePasse = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9]).+$";
    public const string AideMotDePasse = "Ajoutez une majuscule, une minuscule, un chiffre et un caractère spécial.";
    public const string AideTarif = "Indiquez un tarif de 0 à 10 000 DH, avec deux décimales au maximum.";
}
