using System;

public static class Open5eClassExampleUsage
{
    public static string RenderReadablePreview(string rawJson)
    {
        Open5eClass parsed = Open5eClassParser.ParseFromRawJson(rawJson);
        Open5eClassDisplayModel display = Open5eClassParser.ToDisplayModel(parsed);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        sb.AppendLine(display.Title);
        if (!string.IsNullOrWhiteSpace(display.Subtitle))
            sb.AppendLine(display.Subtitle);
        sb.AppendLine(new string('=', 60));

        for (int i = 0; i < display.SummaryItems.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(display.SummaryItems[i].Value))
                sb.AppendLine(display.SummaryItems[i].Label + ": " + display.SummaryItems[i].Value);
        }

        sb.AppendLine();
        sb.AppendLine("SECTIONS");
        sb.AppendLine(new string('-', 60));

        for (int i = 0; i < display.DescriptionSections.Count; i++)
        {
            Open5eClassSection section = display.DescriptionSections[i];
            sb.AppendLine("[" + section.Heading + "]");
            if (!string.IsNullOrWhiteSpace(section.Body))
                sb.AppendLine(section.Body);

            for (int j = 0; j < section.BulletPoints.Count; j++)
                sb.AppendLine(" - " + section.BulletPoints[j]);

            sb.AppendLine();
        }

        if (display.LevelProgression != null && display.LevelProgression.Headers.Count > 0)
        {
            sb.AppendLine("LEVEL TABLE");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Join(" | ", display.LevelProgression.Headers.ToArray()));

            for (int i = 0; i < display.LevelProgression.Rows.Count; i++)
                sb.AppendLine(string.Join(" | ", display.LevelProgression.Rows[i].Cells.ToArray()));

            sb.AppendLine();
        }

        if (display.Archetypes.Count > 0)
        {
            sb.AppendLine("ARCHETYPES");
            sb.AppendLine(new string('-', 60));

            for (int i = 0; i < display.Archetypes.Count; i++)
            {
                Open5eArchetype archetype = display.Archetypes[i];
                sb.AppendLine(archetype.Name);

                for (int j = 0; j < archetype.Sections.Count; j++)
                {
                    sb.AppendLine("  [" + archetype.Sections[j].Heading + "]");
                    if (!string.IsNullOrWhiteSpace(archetype.Sections[j].Body))
                        sb.AppendLine("  " + archetype.Sections[j].Body.Replace("\n", "\n  "));
                }

                sb.AppendLine();
            }
        }

        return sb.ToString();
    }
}
