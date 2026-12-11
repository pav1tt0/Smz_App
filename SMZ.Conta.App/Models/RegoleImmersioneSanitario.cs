namespace SMZ.Conta.App.Models;

public static class RegoleImmersioneSanitario
{
    public static void Valida(bool tecnicoIperbarico, string? apparato, string? categoria, bool haIncarico, string nominativo)
    {
        if (!tecnicoIperbarico || apparato != "CI" || categoria != "CI")
            throw new InvalidOperationException($"{nominativo}: il sanitario puo partecipare solo in C.I., con abilitazione Tecnico iperbarico e categoria ORE C.I.");

        if (haIncarico)
            throw new InvalidOperationException($"{nominativo}: assegna l'assistenza a un'altra persona nell'immersione in cui partecipa in C.I.");
    }
}
