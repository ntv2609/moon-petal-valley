#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public static class TextStudioCSharpScanner
    {
        private static readonly Regex RegexVietnamese = new Regex(@"[\u00C0-\u1EF9]", RegexOptions.Compiled);
        private static readonly Regex RegexRichTags = new Regex(@"<(/?)(b|i|color|size)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RegexFormatToken = new Regex(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);
        private static readonly Regex RegexMethodHeader = new Regex(
            @"(?:public|private|protected|internal|static|override|virtual|async|\s)+\s+[A-Za-z0-9_<>\[\],]+\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(",
            RegexOptions.Compiled);

        private static readonly string[] TechnicalValuePrefixes =
        {
            "flag_", "item_", "npc_", "dlg_", "echo_", "ks_", "bundle_", "crop_", "enemy_", "quest_", "prop_",
            "spawn_", "scene_", "assets/", "moonpetal/", "ui/", "mv_", "mp_", "[mv]", "http://", "https://",
            "resources/", "data/", "prefabs/", "audio/", "shaders/"
        };

        private static readonly string[] BlacklistedImmediateCalls =
        {
            "Debug.Log", "Debug.LogWarning", "Debug.LogError", "Debug.LogFormat", "Debug.Assert",
            "HasFlag", "SetFlag", "HasItem", "AddItemById", "RemoveItem", "GetItemCount", "ReplaceItemInPlace",
            "LoadScene", "GetSceneByName", "Resources.Load", "Shader.Find", "Shader.PropertyToID",
            "PlayerPrefs.Get", "PlayerPrefs.Set", "PlayerPrefs.HasKey", "PlayerPrefs.Delete",
            "LayerMask.NameToLayer", "LayerMask.GetMask", "CompareTag", "FindGameObjectWithTag",
            "GameObject.Find", "transform.Find", "GetById", "UnlockPage", "HasKeepsake", "CollectKeepsake",
            "IsEchoCompleted", "MarkEchoCompleted", "TeleportPlayerTo", "TryGetSpawnPosition",
            "RegisterPortrait", "PlayVoiceBlip", "PushContext", "PopContext", "SetDucking", "ClearDucking",
            "AudioClip.Create", "File.", "Path.", "StartsWith", "EndsWith", "IndexOf", "Equals",
            "GetComponent", "AddComponent", "FindAnyObjectByType", "FindObjectsByType"
        };

        private static readonly string[] BlacklistedLineStatements =
        {
            "Debug.Log", "Debug.Assert", "sortingLayerName", "SaveKey", "LayerMask.", "new GameObject("
        };

        private static readonly string[] WhitelistedDisplayCallTokens =
        {
            "startquicklines", "startquickdialogue", "raisetoastrequested", "toast.show", "showtoast",
            "getinteractprompt", "addbounty", "addrecipe", "createbutton", "showsubtitle", "updatewavehudtext",
            "spawnfloatingtext", "spawnlootpopup", "setsubtitle", "showdialogue"
        };

        public static void ScanAllScripts(List<TextEntryRow> outputRows)
        {
            if (outputRows == null) return;
            string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
            if (!Directory.Exists(scriptsRoot)) return;

            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int f = 0; f < files.Length; f++)
            {
                string fullPath = files[f];
                string relFromAssets = "Assets" + fullPath.Substring(Application.dataPath.Length).Replace('\\', '/');
                if (IsExcludedScript(relFromAssets)) continue;

                string src = File.ReadAllText(fullPath, Encoding.UTF8);
                ExtractLiteralsFromFile(src, relFromAssets, Path.GetFileName(fullPath), outputRows);
            }
        }

        public static void ExtractFromSourceForTest(string src, string relPath, string fileName, List<TextEntryRow> outputRows)
        {
            if (string.IsNullOrEmpty(src) || outputRows == null) return;
            if (IsExcludedScript(relPath)) return;
            ExtractLiteralsFromFile(src, relPath, fileName, outputRows);
        }

        private static bool IsExcludedScript(string relPath)
        {
            string low = relPath.ToLowerInvariant();
            if (low.Contains("/debugtools/")) return true;
            if (low.EndsWith("chapter3debugcolumn.cs") || low.EndsWith("musicdebugoverlay.cs")) return true;
            if (low.EndsWith("vnlocalization.cs")) return true;
            return false;
        }

        private static void ExtractLiteralsFromFile(string src, string relPath, string fileName, List<TextEntryRow> outputRows)
        {
            int len = src.Length;
            int i = 0;
            int line = 1;
            int braceDepth = 0;
            string currentMethod = "";
            int methodDepth = -1;

            while (i < len)
            {
                char c = src[i];

                if (c == '\n')
                {
                    line++;
                    i++;
                    continue;
                }

                // Line comment
                if (c == '/' && i + 1 < len && src[i + 1] == '/')
                {
                    while (i < len && src[i] != '\n') i++;
                    continue;
                }

                // Block comment
                if (c == '/' && i + 1 < len && src[i + 1] == '*')
                {
                    i += 2;
                    while (i < len)
                    {
                        if (src[i] == '\n') line++;
                        if (src[i] == '*' && i + 1 < len && src[i + 1] == '/')
                        {
                            i += 2;
                            break;
                        }
                        i++;
                    }
                    continue;
                }

                // Char literal
                if (c == '\'')
                {
                    i++;
                    while (i < len)
                    {
                        if (src[i] == '\\' && i + 1 < len) { i += 2; continue; }
                        if (src[i] == '\'') { i++; break; }
                        if (src[i] == '\n') break;
                        i++;
                    }
                    continue;
                }

                // Attributes like [Header("...")], [Tooltip("...")], [MenuItem("...")]
                if (c == '[')
                {
                    int lineStart = GetLineStart(src, i);
                    string beforeBracket = src.Substring(lineStart, i - lineStart).Trim();
                    if (beforeBracket.Length == 0 && IsAttributeOpening(src, i + 1))
                    {
                        int attrEnd = FindMatchingBracketOutsideStrings(src, i, '[', ']', ref line);
                        if (attrEnd > i)
                        {
                            i = attrEnd + 1;
                            continue;
                        }
                    }
                }

                // Track braces & method scope
                if (c == '{')
                {
                    braceDepth++;
                    if (methodDepth < 0)
                    {
                        string sig = GetPrecedingSignatureSnippet(src, i);
                        Match mm = RegexMethodHeader.Match(sig);
                        if (mm.Success)
                        {
                            currentMethod = mm.Groups[1].Value;
                            methodDepth = braceDepth;
                        }
                    }
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (braceDepth == methodDepth)
                    {
                        currentMethod = "";
                        methodDepth = -1;
                    }
                    braceDepth = Math.Max(0, braceDepth - 1);
                    i++;
                    continue;
                }

                // Check string literals: $"..." or "..." (skip @"..." and $@"..." verbatim multi-line technical strings)
                if (c == '$' && i + 1 < len && src[i + 1] == '"')
                {
                    if (TryParseInterpolatedString(src, i, out ParsedLiteral lit, out int nextIdx))
                    {
                        lit.LineNumber = line;
                        lit.MethodName = currentMethod;
                        EvaluateAndAddLiteral(src, lit, relPath, fileName, outputRows);
                        i = nextIdx;
                        continue;
                    }
                }
                else if (c == '@' && i + 1 < len && src[i + 1] == '"')
                {
                    // Skip verbatim strings safely (typically regexes, paths, or shaders)
                    i = SkipVerbatimString(src, i, ref line);
                    continue;
                }
                else if (c == '"')
                {
                    if (TryParsePlainString(src, i, out ParsedLiteral lit, out int nextIdx))
                    {
                        lit.LineNumber = line;
                        lit.MethodName = currentMethod;
                        EvaluateAndAddLiteral(src, lit, relPath, fileName, outputRows);
                        i = nextIdx;
                        continue;
                    }
                }

                i++;
            }
        }

        private class ParsedLiteral
        {
            public int SpanStart;
            public int SpanEnd;
            public string RawSlice;
            public string UnescapedText;
            public bool IsInterpolated;
            public List<string> LockedExpressions = new List<string>();
            public int LineNumber;
            public string MethodName;
        }

        private static bool TryParsePlainString(string src, int quoteStart, out ParsedLiteral lit, out int nextIdx)
        {
            lit = null;
            nextIdx = quoteStart + 1;
            int len = src.Length;
            StringBuilder sb = new StringBuilder();
            int i = quoteStart + 1;

            while (i < len)
            {
                char c = src[i];
                if (c == '\\' && i + 1 < len)
                {
                    char n = src[i + 1];
                    switch (n)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        default: sb.Append('\\').Append(n); break;
                    }
                    i += 2;
                    continue;
                }
                if (c == '"')
                {
                    lit = new ParsedLiteral
                    {
                        SpanStart = quoteStart,
                        SpanEnd = i,
                        RawSlice = src.Substring(quoteStart, i - quoteStart + 1),
                        UnescapedText = sb.ToString(),
                        IsInterpolated = false
                    };
                    nextIdx = i + 1;
                    return true;
                }
                if (c == '\n' || c == '\r')
                    return false;

                sb.Append(c);
                i++;
            }
            return false;
        }

        private static bool TryParseInterpolatedString(string src, int dollarStart, out ParsedLiteral lit, out int nextIdx)
        {
            lit = null;
            nextIdx = dollarStart + 2;
            int len = src.Length;
            StringBuilder sb = new StringBuilder();
            List<string> locked = new List<string>();

            int i = dollarStart + 2; // skip $"
            while (i < len)
            {
                char c = src[i];
                if (c == '\\' && i + 1 < len)
                {
                    char n = src[i + 1];
                    switch (n)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        default: sb.Append('\\').Append(n); break;
                    }
                    i += 2;
                    continue;
                }
                if (c == '{')
                {
                    if (i + 1 < len && src[i + 1] == '{')
                    {
                        sb.Append("{{");
                        i += 2;
                        continue;
                    }
                    // Scan balanced { ... } expression
                    int exprEnd = FindClosingInterpolationBrace(src, i);
                    if (exprEnd < 0) return false;
                    string exprToken = src.Substring(i, exprEnd - i + 1);
                    locked.Add(exprToken);
                    sb.Append(exprToken);
                    i = exprEnd + 1;
                    continue;
                }
                if (c == '}')
                {
                    if (i + 1 < len && src[i + 1] == '}')
                    {
                        sb.Append("}}");
                        i += 2;
                        continue;
                    }
                    return false;
                }
                if (c == '"')
                {
                    lit = new ParsedLiteral
                    {
                        SpanStart = dollarStart,
                        SpanEnd = i,
                        RawSlice = src.Substring(dollarStart, i - dollarStart + 1),
                        UnescapedText = sb.ToString(),
                        IsInterpolated = true,
                        LockedExpressions = locked
                    };
                    nextIdx = i + 1;
                    return true;
                }
                if (c == '\n' || c == '\r')
                    return false;

                sb.Append(c);
                i++;
            }
            return false;
        }

        private static int FindClosingInterpolationBrace(string src, int openBrace)
        {
            int depth = 0;
            int len = src.Length;
            int i = openBrace;
            while (i < len)
            {
                char c = src[i];
                if (c == '"')
                {
                    // Skip inner string literal inside interpolation expression
                    i++;
                    while (i < len)
                    {
                        if (src[i] == '\\' && i + 1 < len) { i += 2; continue; }
                        if (src[i] == '"') { i++; break; }
                        if (src[i] == '\n') return -1;
                        i++;
                    }
                    continue;
                }
                if (c == '\'')
                {
                    i++;
                    while (i < len)
                    {
                        if (src[i] == '\\' && i + 1 < len) { i += 2; continue; }
                        if (src[i] == '\'') { i++; break; }
                        if (src[i] == '\n') return -1;
                        i++;
                    }
                    continue;
                }
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return i;
                }
                else if (c == '\n' || c == '\r')
                {
                    return -1;
                }
                i++;
            }
            return -1;
        }

        private static int SkipVerbatimString(string src, int atStart, ref int line)
        {
            int i = atStart + 2;
            while (i < src.Length)
            {
                if (src[i] == '\n') line++;
                if (src[i] == '"')
                {
                    if (i + 1 < src.Length && src[i + 1] == '"')
                    {
                        i += 2;
                        continue;
                    }
                    return i + 1;
                }
                i++;
            }
            return src.Length;
        }

        private static int FindMatchingBracketOutsideStrings(string src, int openIdx, char openCh, char closeCh, ref int line)
        {
            int depth = 0;
            int i = openIdx;
            while (i < src.Length)
            {
                char c = src[i];
                if (c == '\n') line++;
                if (c == '"')
                {
                    i++;
                    while (i < src.Length)
                    {
                        if (src[i] == '\\' && i + 1 < src.Length) { i += 2; continue; }
                        if (src[i] == '"') { i++; break; }
                        if (src[i] == '\n') line++;
                        i++;
                    }
                    continue;
                }
                if (c == openCh) depth++;
                else if (c == closeCh)
                {
                    depth--;
                    if (depth == 0) return i;
                }
                i++;
            }
            return -1;
        }

        private static void EvaluateAndAddLiteral(
            string src,
            ParsedLiteral lit,
            string relPath,
            string fileName,
            List<TextEntryRow> outputRows)
        {
            string val = lit.UnescapedText;
            if (string.IsNullOrWhiteSpace(val)) return;

            string lineText = GetFullLine(src, lit.SpanStart);
            string trimmedLine = lineText.Trim();
            if (trimmedLine.StartsWith("throw ", StringComparison.Ordinal)) return;

            GetEnclosingCallInfo(src, lit.SpanStart, out string immediateCall, out string enclosingCall);

            // Hard technical blacklist
            if (IsBlacklistedContextAndValue(src, lit, lineText, immediateCall, enclosingCall, val))
                return;

            bool hasVn = RegexVietnamese.IsMatch(val);
            bool inDisplayContext = IsWhitelistedDisplayContext(lineText, enclosingCall);

            if (!hasVn && !inDisplayContext)
                return;

            if (!hasVn)
            {
                // Require real human words/labels (avoid bare identifiers)
                if (LooksLikeTechnicalToken(val)) return;
            }

            ClassificationResult cls = TextStudioClassifier.ClassifyCSharpLiteral(
                relPath, fileName, lit.MethodName, enclosingCall, lineText, val);

            // Extract speaker & context
            string speaker = "";
            bool isConcat = false;
            string context = BuildContextDescription(src, lit, trimmedLine, enclosingCall, out speaker, out isConcat);

            TextEntryRow row = new TextEntryRow
            {
                RowId = TextStudioLabels.BuildStableRowId("CS", relPath, "L" + lit.LineNumber + "@" + lit.SpanStart),
                MainCategory = cls.MainCategory,
                SubCategory = cls.SubCategory,
                Chapter = cls.Chapter,
                SourceKind = lit.IsInterpolated ? TextSourceKind.CSharpInterpolatedLiteral : TextSourceKind.CSharpPlainLiteral,
                SourceLabel = fileName,
                AssetPath = relPath,
                LocationDetail = "Dòng " + lit.LineNumber + (string.IsNullOrEmpty(lit.MethodName) ? "" : " • " + lit.MethodName + "()"),
                ContextLabel = context,
                Speaker = speaker,
                LineNumber = lit.LineNumber,
                SpanStart = lit.SpanStart,
                SpanEnd = lit.SpanEnd,
                OriginalRawLiteral = lit.RawSlice,
                IsInterpolated = lit.IsInterpolated,
                IsConcatFragment = isConcat,
                LockedExpressions = new List<string>(lit.LockedExpressions),
                OriginalText = val,
                CurrentText = val
            };

            ValidateRow(row);
            outputRows.Add(row);
        }

        private static bool IsBlacklistedContextAndValue(
            string src,
            ParsedLiteral lit,
            string lineText,
            string immediateCall,
            string enclosingCall,
            string val)
        {
            // Value patterns
            string lowVal = val.Trim().ToLowerInvariant();
            for (int i = 0; i < TechnicalValuePrefixes.Length; i++)
            {
                if (lowVal.StartsWith(TechnicalValuePrefixes[i], StringComparison.Ordinal))
                    return true;
            }
            if (lowVal.StartsWith("#") && lowVal.Length <= 9 && !lowVal.Contains(" "))
                return true;

            // Blacklisted immediate call wrapping this literal (never blocks ternary/concat display strings on same line!)
            if (!string.IsNullOrEmpty(immediateCall))
            {
                for (int i = 0; i < BlacklistedImmediateCalls.Length; i++)
                {
                    if (immediateCall.IndexOf(BlacklistedImmediateCalls[i], StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }

            // Whole-statement non-display lines
            for (int i = 0; i < BlacklistedLineStatements.Length; i++)
            {
                if (lineText.IndexOf(BlacklistedLineStatements[i], StringComparison.Ordinal) >= 0)
                    return true;
            }

            // Comparison operators immediately adjacent (==, !=, case "...")
            string before = src.Substring(Math.Max(0, lit.SpanStart - 16), Math.Min(16, lit.SpanStart)).TrimEnd();
            int afterLen = Math.Min(12, src.Length - (lit.SpanEnd + 1));
            string after = afterLen > 0 ? src.Substring(lit.SpanEnd + 1, afterLen).TrimStart() : "";

            if (before.EndsWith("==") || before.EndsWith("!=") || before.EndsWith("case") ||
                after.StartsWith("==") || after.StartsWith("!=") || before.EndsWith("=>") && lineText.Contains("SaveKey"))
                return true;

            // Const/field ID declarations
            if ((lineText.Contains("const string ") || lineText.Contains("readonly string ") || lineText.Contains("SaveKey")) &&
                !RegexVietnamese.IsMatch(val))
                return true;

            // Pure tag or pure punctuation
            string strippedTags = RegexRichTags.Replace(val, "").Trim();
            if (string.IsNullOrEmpty(strippedTags) && !lit.IsInterpolated)
                return true;

            // Check if value is purely code interpolation with no text (e.g. $"{x}")
            if (lit.IsInterpolated)
            {
                string withoutExprs = val;
                for (int i = 0; i < lit.LockedExpressions.Count; i++)
                    withoutExprs = withoutExprs.Replace(lit.LockedExpressions[i], "");
                if (string.IsNullOrWhiteSpace(withoutExprs.Trim('-', ':', '/', '|', ' ', '(', ')', '[', ']')))
                    return true;
            }

            return false;
        }

        private static bool IsWhitelistedDisplayContext(string lineText, string enclosingCall)
        {
            string combined = ((lineText ?? "") + " " + (enclosingCall ?? "")).ToLowerInvariant();
            for (int i = 0; i < WhitelistedDisplayCallTokens.Length; i++)
            {
                if (combined.Contains(WhitelistedDisplayCallTokens[i])) return true;
            }
            if (combined.Contains(".text =") || combined.Contains(".text=")) return true;
            return false;
        }

        private static bool LooksLikeTechnicalToken(string val)
        {
            string trimmed = val.Trim();
            if (trimmed.Length <= 1) return true;
            bool hasLetter = false;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (char.IsLetter(trimmed[i])) { hasLetter = true; break; }
            }
            if (!hasLetter) return true;

            // snake_case or camelCase single token without spaces
            if (!trimmed.Contains(" "))
            {
                if (trimmed.Contains("_") || trimmed.Contains("/") || trimmed.Contains("."))
                    return true;
            }
            return false;
        }

        private static string BuildContextDescription(
            string src,
            ParsedLiteral lit,
            string trimmedLine,
            string enclosingCall,
            out string speaker,
            out bool isConcat)
        {
            speaker = "";
            isConcat = false;
            string callLow = (enclosingCall ?? "").ToLowerInvariant();
            bool isQuickDlg = callLow.Contains("startquicklines") || callLow.Contains("startquickdialogue");

            if (isQuickDlg)
            {
                // Look backwards on the same tuple/call for ("Speaker", "Body")
                int searchBack = Math.Max(0, lit.SpanStart - 160);
                string prevSlice = src.Substring(searchBack, lit.SpanStart - searchBack);
                int commaIdx = prevSlice.LastIndexOf(',');
                int openParenIdx = prevSlice.LastIndexOf('(');
                if (commaIdx > openParenIdx && openParenIdx >= 0)
                {
                    string arg1 = prevSlice.Substring(openParenIdx + 1, commaIdx - openParenIdx - 1).Trim();
                    if (arg1.StartsWith("\"") && arg1.EndsWith("\"") && arg1.Length >= 2)
                    {
                        speaker = arg1.Substring(1, arg1.Length - 2);
                        return "Câu thoại trong code (" + enclosingCall + ")";
                    }
                }
                else if (openParenIdx >= 0)
                {
                    // This literal itself is arg1 (speaker label)
                    int lookAheadLen = Math.Min(120, src.Length - (lit.SpanEnd + 1));
                    if (lookAheadLen > 0 && src.Substring(lit.SpanEnd + 1, lookAheadLen).TrimStart().StartsWith(","))
                    {
                        speaker = lit.UnescapedText;
                        return "Tên người nói trong " + enclosingCall;
                    }
                }
            }

            // Check concatenation neighbor '+'
            int beforeIdx = lit.SpanStart - 1;
            while (beforeIdx >= 0 && char.IsWhiteSpace(src[beforeIdx])) beforeIdx--;
            int afterIdx = lit.SpanEnd + 1;
            while (afterIdx < src.Length && char.IsWhiteSpace(src[afterIdx])) afterIdx++;
            isConcat = (beforeIdx >= 0 && src[beforeIdx] == '+') || (afterIdx < src.Length && src[afterIdx] == '+');

            if (isConcat)
            {
                string preview = trimmedLine.Length > 100 ? trimmedLine.Substring(0, 100) + "..." : trimmedLine;
                return "Ghép biến: " + preview;
            }

            if (lit.IsInterpolated)
                return "Chuỗi có biến khóa cứng ($Template) — KHÔNG xóa các cụm {...}";

            return string.IsNullOrEmpty(enclosingCall) ? "Chuỗi hiển thị trong C#" : "Gọi hàm: " + enclosingCall;
        }

        private static void GetEnclosingCallInfo(string src, int pos, out string immediateCall, out string outerCall)
        {
            immediateCall = "";
            outerCall = "";
            int parenDepth = 0;
            int braceDepth = 0;
            int minPos = Math.Max(0, pos - 4500);

            for (int i = pos - 1; i >= minPos; i--)
            {
                char c = src[i];

                // Skip backward over string literals so parens/braces inside previous strings never confuse depth
                if (c == '"' && (i == 0 || src[i - 1] != '\\'))
                {
                    i--;
                    while (i >= minPos)
                    {
                        if (src[i] == '"' && !IsEscapedQuoteBackward(src, i))
                            break;
                        if (src[i] == '\n') break;
                        i--;
                    }
                    continue;
                }

                if (c == ';' && parenDepth == 0 && braceDepth == 0)
                    break;

                if (c == '}') braceDepth++;
                else if (c == '{')
                {
                    if (braceDepth > 0) braceDepth--;
                    else
                    {
                        // Reached opening '{' of an array/collection initializer like new[] { ... } or a block
                        // Keep walking only if preceded by new[] / => / parens, else stop at method body brace
                        string beforeBrace = src.Substring(Math.Max(0, i - 32), Math.Min(32, i)).TrimEnd();
                        if (!beforeBrace.EndsWith("]") && !beforeBrace.EndsWith(")") && !beforeBrace.EndsWith("=") &&
                            !beforeBrace.EndsWith(",") && !beforeBrace.EndsWith("{"))
                            break;
                    }
                }
                else if (c == ')') parenDepth++;
                else if (c == '(')
                {
                    if (parenDepth > 0)
                    {
                        parenDepth--;
                    }
                    else
                    {
                        string ident = ReadIdentifierBefore(src, i);
                        if (!string.IsNullOrEmpty(ident) && !IsCSharpControlKeyword(ident))
                        {
                            if (string.IsNullOrEmpty(immediateCall))
                                immediateCall = ident;

                            outerCall = ident;
                            string low = ident.ToLowerInvariant();
                            if (low.Contains("startquicklines") || low.Contains("startquickdialogue") ||
                                low.Contains("raisetoastrequested") || low.Contains("showsubtitle"))
                            {
                                return;
                            }
                            // For a single method call wrapping directly, return unless it's an inner helper inside a quick dialogue
                            if (!string.IsNullOrEmpty(immediateCall) && pos - i < 200)
                            {
                                // Keep walking only if we might be inside StartQuickLines(...)
                                if (!low.Contains("format") && !low.Contains("join"))
                                    return;
                            }
                            return;
                        }
                    }
                }
            }
        }

        private static bool IsEscapedQuoteBackward(string src, int quotePos)
        {
            int backslashes = 0;
            int k = quotePos - 1;
            while (k >= 0 && src[k] == '\\')
            {
                backslashes++;
                k--;
            }
            return (backslashes % 2) == 1;
        }

        private static string ReadIdentifierBefore(string src, int openParenPos)
        {
            int end = openParenPos - 1;
            while (end >= 0 && char.IsWhiteSpace(src[end])) end--;
            if (end < 0) return "";
            int start = end;
            while (start >= 0 && (char.IsLetterOrDigit(src[start]) || src[start] == '_' || src[start] == '.'))
                start--;
            start++;
            return end >= start ? src.Substring(start, end - start + 1) : "";
        }

        private static bool IsCSharpControlKeyword(string ident)
        {
            return ident == "new" || ident == "return" || ident == "if" || ident == "else" ||
                   ident == "while" || ident == "for" || ident == "foreach" || ident == "switch" ||
                   ident == "typeof" || ident == "nameof" || ident == "await" || ident == "catch";
        }

        private static string GetPrecedingSignatureSnippet(string src, int bracePos)
        {
            int start = Math.Max(0, bracePos - 180);
            int semi = src.LastIndexOf(';', bracePos - 1);
            int prevBrace = src.LastIndexOf('}', bracePos - 1);
            int openBrace = src.LastIndexOf('{', bracePos - 1);
            int cut = Math.Max(start, Math.Max(semi, Math.Max(prevBrace, openBrace)) + 1);
            return src.Substring(cut, bracePos - cut);
        }

        private static int GetLineStart(string src, int pos)
        {
            int idx = src.LastIndexOf('\n', Math.Max(0, pos - 1));
            return idx < 0 ? 0 : idx + 1;
        }

        private static string GetFullLine(string src, int pos)
        {
            int start = GetLineStart(src, pos);
            int end = src.IndexOf('\n', pos);
            if (end < 0) end = src.Length;
            return src.Substring(start, end - start).TrimEnd('\r');
        }

        private static bool IsAttributeOpening(string src, int afterBracket)
        {
            int i = afterBracket;
            while (i < src.Length && char.IsWhiteSpace(src[i])) i++;
            string rem = src.Substring(i, Math.Min(24, src.Length - i));
            return rem.StartsWith("Header", StringComparison.Ordinal) ||
                   rem.StartsWith("Tooltip", StringComparison.Ordinal) ||
                   rem.StartsWith("CreateAssetMenu", StringComparison.Ordinal) ||
                   rem.StartsWith("MenuItem", StringComparison.Ordinal) ||
                   rem.StartsWith("ContextMenu", StringComparison.Ordinal) ||
                   rem.StartsWith("FormerlySerializedAs", StringComparison.Ordinal) ||
                   rem.StartsWith("Range", StringComparison.Ordinal);
        }

        // =====================================================================
        // VALIDATION
        // =====================================================================
        public static void ValidateRow(TextEntryRow row)
        {
            if (row == null) return;
            row.ValidationSeverity = TextValidationSeverity.None;
            row.ValidationMessage = "";

            string cur = row.CurrentText ?? "";
            string orig = row.OriginalText ?? "";

            // 1. Check mojibake
            if (cur.IndexOf('\uFFFD') >= 0)
            {
                row.ValidationSeverity = TextValidationSeverity.Error;
                row.ValidationMessage = "Phát hiện ký tự lỗi font (U+FFFD ''). Hãy sửa lại chữ tiếng Việt.";
                return;
            }

            // 2. Interpolated expression integrity (HARD ERROR)
            if (row.SourceKind == TextSourceKind.CSharpInterpolatedLiteral)
            {
                if (!ValidateInterpolatedTokens(cur, row.LockedExpressions, out string err))
                {
                    row.ValidationSeverity = TextValidationSeverity.Error;
                    row.ValidationMessage = err;
                    return;
                }
            }

            // 3. string.Format placeholder check ({0}, {1}...)
            MatchCollection origFmt = RegexFormatToken.Matches(orig);
            if (origFmt.Count > 0)
            {
                for (int i = 0; i < origFmt.Count; i++)
                {
                    string tok = origFmt[i].Value;
                    if (!cur.Contains(tok))
                    {
                        row.ValidationSeverity = TextValidationSeverity.Error;
                        row.ValidationMessage = "Thiếu mã định dạng bắt buộc '" + tok + "' có trong bản gốc.";
                        return;
                    }
                }
            }

            // 4. TMP Rich-Text tag balance check (skip partial concat fragments where opening & closing tags are split across '+')
            if (!row.IsConcatFragment && !AreRichTagsBalanced(cur, out string tagWarn))
            {
                row.ValidationSeverity = TextValidationSeverity.Warning;
                row.ValidationMessage = tagWarn;
                return;
            }

            // 5. Missing key in StringTable or accidental blanking
            if (row.SourceKind == TextSourceKind.StringTableMissingKey && string.IsNullOrEmpty(cur))
            {
                row.ValidationSeverity = TextValidationSeverity.Warning;
                row.ValidationMessage = "Key '" + row.StringTableKey + "' chưa có trong VNStringTable.asset.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(orig) && string.IsNullOrWhiteSpace(cur))
            {
                row.ValidationSeverity = TextValidationSeverity.Warning;
                row.ValidationMessage = "Bạn đang xóa trắng một dòng vốn có nội dung.";
            }
        }

        private static bool ValidateInterpolatedTokens(string text, List<string> expectedTokens, out string error)
        {
            error = "";
            List<string> found = new List<string>();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '{')
                {
                    if (i + 1 < text.Length && text[i + 1] == '{') { i += 2; continue; }
                    int end = FindClosingInterpolationBrace(text, i);
                    if (end < 0)
                    {
                        error = "Lỗi cú pháp C#: Có dấu '{' chưa được đóng '}' đúng cách!";
                        return false;
                    }
                    found.Add(text.Substring(i, end - i + 1));
                    i = end + 1;
                    continue;
                }
                if (c == '}')
                {
                    if (i + 1 < text.Length && text[i + 1] == '}') { i += 2; continue; }
                    error = "Lỗi cú pháp C#: Dư dấu '}' không hợp lệ!";
                    return false;
                }
                i++;
            }

            int expectedCount = expectedTokens != null ? expectedTokens.Count : 0;
            if (found.Count != expectedCount)
            {
                error = "Số lượng biến code khóa cứng {...} bị thay đổi (gốc: " + expectedCount + ", hiện tại: " + found.Count + "). Không thể lưu!";
                return false;
            }

            for (int k = 0; k < expectedCount; k++)
            {
                if (!string.Equals(found[k], expectedTokens[k], StringComparison.Ordinal))
                {
                    error = "Biến code khóa cứng bị sửa hoặc đổi thứ tự: cần '" + expectedTokens[k] + "' nhưng thấy '" + found[k] + "'.";
                    return false;
                }
            }
            return true;
        }

        private static bool AreRichTagsBalanced(string text, out string warning)
        {
            warning = "";
            Stack<string> stack = new Stack<string>();
            MatchCollection matches = RegexRichTags.Matches(text);
            for (int i = 0; i < matches.Count; i++)
            {
                bool isClose = matches[i].Groups[1].Value == "/";
                string tag = matches[i].Groups[2].Value.ToLowerInvariant();
                if (!isClose)
                {
                    stack.Push(tag);
                }
                else
                {
                    if (stack.Count == 0 || stack.Peek() != tag)
                    {
                        warning = "Thẻ định dạng <" + tag + ">...</" + tag + "> có thể chưa cân đối.";
                        return false;
                    }
                    stack.Pop();
                }
            }
            if (stack.Count > 0)
            {
                warning = "Có thẻ <" + stack.Peek() + "> mở nhưng chưa đóng </" + stack.Peek() + ">.";
                return false;
            }
            return true;
        }

        // =====================================================================
        // SAFE PATCHING & BACKUP
        // =====================================================================
        public static int SaveCSharpRows(
            Dictionary<string, List<TextEntryRow>> dirtyByRelPath,
            string backupFolderRoot,
            List<string> errorMessages)
        {
            if (dirtyByRelPath == null || dirtyByRelPath.Count == 0) return 0;

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            Directory.CreateDirectory(backupFolderRoot);
            int savedCount = 0;

            foreach (KeyValuePair<string, List<TextEntryRow>> kv in dirtyByRelPath)
            {
                string relPath = kv.Key;
                string fullPath = Path.Combine(projectRoot, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(fullPath))
                {
                    errorMessages.Add("Không tìm thấy file C#: " + relPath);
                    continue;
                }

                string content = File.ReadAllText(fullPath, Encoding.UTF8);
                List<TextEntryRow> rows = kv.Value;

                // Fingerprint pre-check for every row in this file before modifying anything
                bool fingerprintOk = true;
                for (int i = 0; i < rows.Count; i++)
                {
                    TextEntryRow r = rows[i];
                    if (r.SpanStart < 0 || r.SpanEnd >= content.Length || r.SpanStart >= r.SpanEnd)
                    {
                        errorMessages.Add("Vị trí index không hợp lệ ở " + relPath + " dòng " + r.LineNumber);
                        fingerprintOk = false;
                        break;
                    }
                    string slice = content.Substring(r.SpanStart, r.SpanEnd - r.SpanStart + 1);
                    if (!string.Equals(slice, r.OriginalRawLiteral, StringComparison.Ordinal))
                    {
                        errorMessages.Add("File " + relPath + " đã thay đổi bên ngoài kể từ lần quét cuối (dòng " + r.LineNumber + "). Hãy bấm 'Quét Toàn Bộ Game' lại trước khi lưu.");
                        fingerprintOk = false;
                        break;
                    }
                }
                if (!fingerprintOk) continue;

                // Backup preserving relative path inside backupFolderRoot
                string backupDest = Path.Combine(backupFolderRoot, relPath.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(backupDest));
                File.Copy(fullPath, backupDest, true);

                // Sort descending by SpanStart so earlier offsets never shift
                rows.Sort((a, b) => b.SpanStart.CompareTo(a.SpanStart));
                StringBuilder sb = new StringBuilder(content);

                for (int i = 0; i < rows.Count; i++)
                {
                    TextEntryRow r = rows[i];
                    string replacement = r.SourceKind == TextSourceKind.CSharpInterpolatedLiteral
                        ? "$\"" + EscapeInterpolatedPreservingBraces(r.CurrentText ?? "") + "\""
                        : "\"" + EscapePlainLiteral(r.CurrentText ?? "") + "\"";

                    int oldLen = r.SpanEnd - r.SpanStart + 1;
                    sb.Remove(r.SpanStart, oldLen);
                    sb.Insert(r.SpanStart, replacement);
                    savedCount++;
                }

                File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
            }

            return savedCount;
        }

        private static string EscapePlainLiteral(string raw)
        {
            StringBuilder sb = new StringBuilder(raw.Length + 8);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private static string EscapeInterpolatedPreservingBraces(string raw)
        {
            StringBuilder sb = new StringBuilder(raw.Length + 8);
            int i = 0;
            while (i < raw.Length)
            {
                char c = raw[i];
                if (c == '{')
                {
                    if (i + 1 < raw.Length && raw[i + 1] == '{')
                    {
                        sb.Append("{{");
                        i += 2;
                        continue;
                    }
                    int end = FindClosingInterpolationBrace(raw, i);
                    if (end > i)
                    {
                        // Copy {...} verbatim!
                        sb.Append(raw, i, end - i + 1);
                        i = end + 1;
                        continue;
                    }
                }
                if (c == '}')
                {
                    if (i + 1 < raw.Length && raw[i + 1] == '}')
                    {
                        sb.Append("}}");
                        i += 2;
                        continue;
                    }
                }
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
                i++;
            }
            return sb.ToString();
        }

        public static List<string> GetBackupSnapshotDirectories()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string root = Path.Combine(projectRoot, "_text_studio_backup");
            List<string> dirs = new List<string>();
            if (!Directory.Exists(root)) return dirs;
            string[] arr = Directory.GetDirectories(root);
            Array.Sort(arr, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(arr);
            dirs.AddRange(arr);
            return dirs;
        }

        public static int RestoreBackupSnapshot(string backupDir)
        {
            if (string.IsNullOrEmpty(backupDir) || !Directory.Exists(backupDir)) return 0;
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string[] files = Directory.GetFiles(backupDir, "*.cs", SearchOption.AllDirectories);
            int restored = 0;
            for (int i = 0; i < files.Length; i++)
            {
                string src = files[i];
                string rel = src.Substring(backupDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string dest = Path.Combine(projectRoot, rel);
                if (File.Exists(dest))
                {
                    File.Copy(src, dest, true);
                    restored++;
                }
            }
            if (restored > 0) AssetDatabase.Refresh();
            return restored;
        }
    }
}
#endif
