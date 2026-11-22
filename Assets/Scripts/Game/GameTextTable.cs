using System;
using System.Collections.Generic;
using System.Text;

namespace Autobattler
{
    /// <summary>
    /// The text table parsed from Text.csv: one row per key and one column per language (<c>key,en,...</c>). It is
    /// plain C# so it can be tested without a file. A missing cell falls back to English and an unknown key shows as
    /// <c>#key</c>.
    /// </summary>
    public sealed class GameTextTable
    {
        public const string FALLBACK_LANGUAGE = "en";
        public const string LANGUAGE_NAME_KEY = "language.name";

        private const string KEY_COLUMN = "key";
        private const char BYTE_ORDER_MARK = '﻿';

        private readonly string[] languages;
        private readonly Dictionary<string, string[]> rows;
        private readonly int fallbackColumn;

        private GameTextTable(string[] languages, Dictionary<string, string[]> rows)
        {
            this.languages = languages;
            this.rows = rows;
            fallbackColumn = Array.IndexOf(languages, FALLBACK_LANGUAGE);
        }

        /// <summary>The language codes in column order, such as <c>en</c>.</summary>
        public IReadOnlyList<string> Languages => languages;

        /// <summary>A table with no rows, where every key shows as <c>#key</c>.</summary>
        public static GameTextTable Empty()
        {
            return new GameTextTable(new[] { FALLBACK_LANGUAGE }, new Dictionary<string, string[]>());
        }

        /// <summary>Parses CSV text with a <c>key,en,...</c> header. Fields may be quoted; CRLF and LF both end a row.</summary>
        public static GameTextTable Parse(string csv)
        {
            if (csv == null)
            {
                throw new ArgumentNullException(nameof(csv));
            }

            List<List<string>> records = ReadRecords(csv.TrimStart(BYTE_ORDER_MARK));
            if (records.Count == 0 || !string.Equals(records[0][0].Trim(), KEY_COLUMN, StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("The text table must start with a header row that begins with '" + KEY_COLUMN + "'.");
            }

            string[] languages = ReadLanguages(records[0]);
            var rows = new Dictionary<string, string[]>();
            for (int i = 1; i < records.Count; i++)
            {
                string key = records[i][0].Trim();
                if (key.Length > 0)
                {
                    rows[key] = ReadCells(records[i], languages.Length);
                }
            }

            return new GameTextTable(languages, rows);
        }

        /// <summary>The text for a key in a language, in English when that cell is empty, or <c>#key</c> when there is none.</summary>
        public string Get(string key, string language)
        {
            if (key != null && rows.TryGetValue(key, out string[] cells))
            {
                string text = CellText(cells, Array.IndexOf(languages, language));
                if (text.Length == 0)
                {
                    text = CellText(cells, fallbackColumn);
                }

                if (text.Length > 0)
                {
                    return text;
                }
            }

            return "#" + key;
        }

        /// <summary>A language's own name, from the <c>language.name</c> row.</summary>
        public string GetLanguageName(string language)
        {
            return Get(LANGUAGE_NAME_KEY, language);
        }

        private static string CellText(string[] cells, int column)
        {
            return column >= 0 && column < cells.Length ? cells[column] : string.Empty;
        }

        private static string[] ReadLanguages(List<string> header)
        {
            var languages = new string[header.Count - 1];
            for (int i = 0; i < languages.Length; i++)
            {
                languages[i] = header[i + 1].Trim();
            }

            return languages;
        }

        private static string[] ReadCells(List<string> record, int languageCount)
        {
            var cells = new string[languageCount];
            for (int i = 0; i < languageCount; i++)
            {
                cells[i] = i + 1 < record.Count ? record[i + 1] : string.Empty;
            }

            return cells;
        }

        /// <summary>Splits CSV text into records of fields. Blank lines are dropped.</summary>
        private static List<List<string>> ReadRecords(string text)
        {
            var records = new List<List<string>>();
            var fields = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c != '"')
                    {
                        field.Append(c);
                    }
                    else if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    fields.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    EndRecord(records, fields, field);
                    fields = new List<string>();
                }
                else
                {
                    field.Append(c);
                }
            }

            EndRecord(records, fields, field);
            return records;
        }

        private static void EndRecord(List<List<string>> records, List<string> fields, StringBuilder field)
        {
            fields.Add(field.ToString());
            field.Clear();
            bool isBlankLine = fields.Count == 1 && fields[0].Length == 0;
            if (!isBlankLine)
            {
                records.Add(fields);
            }
        }
    }
}
