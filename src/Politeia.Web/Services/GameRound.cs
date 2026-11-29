namespace Politeia.Web.Services;

/// <summary>Une réponse proposée dans un jeu du guide : petit repère (numéro d'article…), libellé et icône.</summary>
public sealed record GameChoice(string? Badge, string Label, string Icon);

/// <summary>Une manche de jeu (voir SituationGame.razor) : la situation, les réponses, l'indice de la bonne, l'explication.</summary>
public sealed record GameRound(string Text, IReadOnlyList<GameChoice> Choices, int Answer, string Explanation);
