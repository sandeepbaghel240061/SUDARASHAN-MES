namespace MES.Shared.WebComponents;

/// <summary>
/// The texts of the web components in several languages (the "Dictionary Links" of the portal). A text that is not
/// translated into the language asked for is shown in English.
/// </summary>
public static class WebComponentText
{
    public static readonly IReadOnlyList<string> Languages = ["en", "de", "fr", "es"];

    private static readonly Dictionary<string, Dictionary<string, string>> Translations = new(StringComparer.OrdinalIgnoreCase)
    {
        ["defects3d.from"] = new() { ["en"] = "From", ["de"] = "Von", ["fr"] = "Du", ["es"] = "Desde" },
        ["defects3d.to"] = new() { ["en"] = "To", ["de"] = "Bis", ["fr"] = "Au", ["es"] = "Hasta" },
        ["defects3d.order"] = new() { ["en"] = "Order", ["de"] = "Auftrag", ["fr"] = "Ordre", ["es"] = "Orden" },
        ["defects3d.lot"] = new() { ["en"] = "Lot", ["de"] = "Charge", ["fr"] = "Lot", ["es"] = "Lote" },
        ["defects3d.serial"] = new() { ["en"] = "Serial number", ["de"] = "Seriennummer", ["fr"] = "Numéro de série", ["es"] = "Número de serie" },
        ["defects3d.status"] = new() { ["en"] = "Status", ["de"] = "Status", ["fr"] = "Statut", ["es"] = "Estado" },
        ["defects3d.open"] = new() { ["en"] = "Open", ["de"] = "Offen", ["fr"] = "Ouvert", ["es"] = "Abierto" },
        ["defects3d.resolved"] = new() { ["en"] = "Resolved", ["de"] = "Erledigt", ["fr"] = "Résolu", ["es"] = "Resuelto" },
        ["defects3d.applyFilter"] = new() { ["en"] = "Apply filter", ["de"] = "Filter anwenden", ["fr"] = "Appliquer le filtre", ["es"] = "Aplicar filtro" },
        ["defects3d.colourByDefects"] = new() { ["en"] = "Colour by defects", ["de"] = "Nach Fehlern einfärben", ["fr"] = "Colorer selon les défauts", ["es"] = "Colorear por defectos" },
        ["defects3d.count"] = new() { ["en"] = "Defect count", ["de"] = "Fehleranzahl", ["fr"] = "Nombre de défauts", ["es"] = "Número de defectos" },
        ["defects3d.quantity"] = new() { ["en"] = "Quantity", ["de"] = "Menge", ["fr"] = "Quantité", ["es"] = "Cantidad" },
        ["defects3d.severityScore"] = new() { ["en"] = "Severity score", ["de"] = "Schweregrad-Punkte", ["fr"] = "Score de gravité", ["es"] = "Puntuación de gravedad" },
        ["defects3d.none"] = new() { ["en"] = "none", ["de"] = "keine", ["fr"] = "aucun", ["es"] = "ninguno" },
        ["defects3d.most"] = new() { ["en"] = "most", ["de"] = "meiste", ["fr"] = "le plus", ["es"] = "más" },
        ["defects3d.tabRecord"] = new() { ["en"] = "Record", ["de"] = "Erfassen", ["fr"] = "Saisir", ["es"] = "Registrar" },
        ["defects3d.tabDefects"] = new() { ["en"] = "Defects", ["de"] = "Fehler", ["fr"] = "Défauts", ["es"] = "Defectos" },
        ["defects3d.tabHeatMap"] = new() { ["en"] = "Heat-map", ["de"] = "Heatmap", ["fr"] = "Carte thermique", ["es"] = "Mapa de calor" },
        ["defects3d.tabPareto"] = new() { ["en"] = "Pareto", ["de"] = "Pareto", ["fr"] = "Pareto", ["es"] = "Pareto" },
        ["defects3d.viewOnly"] = new() { ["en"] = "You may look at defects but not record them.", ["de"] = "Sie dürfen Fehler ansehen, aber nicht erfassen.", ["fr"] = "Vous pouvez consulter les défauts mais pas les saisir.", ["es"] = "Puede ver los defectos pero no registrarlos." },
        ["defects3d.pressToPlace"] = new() { ["en"] = "Press the button, then click on the model where the defect is.", ["de"] = "Taste drücken und dann die Fehlerstelle am Modell anklicken.", ["fr"] = "Appuyez sur le bouton puis cliquez sur le modèle à l'endroit du défaut.", ["es"] = "Pulse el botón y haga clic en el modelo donde está el defecto." },
        ["defects3d.placeDefect"] = new() { ["en"] = "Place a defect", ["de"] = "Fehler platzieren", ["fr"] = "Placer un défaut", ["es"] = "Colocar un defecto" },
        ["defects3d.clickOnModel"] = new() { ["en"] = "Click on the model where the defect is. Set Explode to 0 first if the model is taken apart.", ["de"] = "Fehlerstelle am Modell anklicken. Bei zerlegtem Modell zuerst Explode auf 0 stellen.", ["fr"] = "Cliquez sur le modèle à l'endroit du défaut. Mettez d'abord Explode à 0 si le modèle est éclaté.", ["es"] = "Haga clic en el modelo donde está el defecto. Ponga antes Explode a 0 si el modelo está desmontado." },
        ["defects3d.part"] = new() { ["en"] = "Part", ["de"] = "Teil", ["fr"] = "Pièce", ["es"] = "Pieza" },
        ["defects3d.defectType"] = new() { ["en"] = "Defect type", ["de"] = "Fehlerart", ["fr"] = "Type de défaut", ["es"] = "Tipo de defecto" },
        ["defects3d.reason"] = new() { ["en"] = "Reason", ["de"] = "Grund", ["fr"] = "Motif", ["es"] = "Motivo" },
        ["defects3d.severity"] = new() { ["en"] = "Severity", ["de"] = "Schweregrad", ["fr"] = "Gravité", ["es"] = "Gravedad" },
        ["defects3d.notes"] = new() { ["en"] = "Notes", ["de"] = "Notizen", ["fr"] = "Remarques", ["es"] = "Notas" },
        ["defects3d.reportNcr"] = new() { ["en"] = "Also report a nonconformance (NCR)", ["de"] = "Auch eine Abweichung (NCR) melden", ["fr"] = "Signaler aussi une non-conformité (NCR)", ["es"] = "Informar también una no conformidad (NCR)" },
        ["defects3d.saveDefect"] = new() { ["en"] = "Save defect", ["de"] = "Fehler speichern", ["fr"] = "Enregistrer le défaut", ["es"] = "Guardar defecto" },
        ["defects3d.cancel"] = new() { ["en"] = "Cancel", ["de"] = "Abbrechen", ["fr"] = "Annuler", ["es"] = "Cancelar" },
        ["defects3d.noDefects"] = new() { ["en"] = "No defects for this filter.", ["de"] = "Keine Fehler für diesen Filter.", ["fr"] = "Aucun défaut pour ce filtre.", ["es"] = "Ningún defecto para este filtro." },
        ["defects3d.groupBy"] = new() { ["en"] = "Group by", ["de"] = "Gruppieren nach", ["fr"] = "Grouper par", ["es"] = "Agrupar por" },
        ["defects3d.groupComponent"] = new() { ["en"] = "Component (part)", ["de"] = "Komponente (Teil)", ["fr"] = "Composant (pièce)", ["es"] = "Componente (pieza)" },
        ["defects3d.groupDefectType"] = new() { ["en"] = "Defect type", ["de"] = "Fehlerart", ["fr"] = "Type de défaut", ["es"] = "Tipo de defecto" },
        ["defects3d.groupReason"] = new() { ["en"] = "Reason", ["de"] = "Grund", ["fr"] = "Motif", ["es"] = "Motivo" },
        ["defects3d.modelNotFound"] = new() { ["en"] = "The 3D model '{0}' was not found.", ["de"] = "Das 3D-Modell '{0}' wurde nicht gefunden.", ["fr"] = "Le modèle 3D '{0}' est introuvable.", ["es"] = "No se encontró el modelo 3D '{0}'." },
    };

    /// <summary>The text for a key in the language (for example "de" or "de-DE"), English when there is no translation.</summary>
    public static string Get(string key, string? language)
    {
        if (!Translations.TryGetValue(key, out var byLanguage))
        {
            return key;
        }
        var shortLanguage = (language ?? "en").Trim().Split('-', '_')[0].ToLowerInvariant();
        if (byLanguage.TryGetValue(shortLanguage, out var text))
        {
            return text;
        }
        return byLanguage["en"];
    }

    public static IReadOnlyCollection<string> Keys => Translations.Keys;
}
