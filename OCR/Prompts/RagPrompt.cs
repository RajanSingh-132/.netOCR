namespace OCR.Prompts
{
    public static class RagPrompt
    {
        public static string DynamicExtractionPrompt(string text)
        {
            return $@"
You are an elite document parser. You receive raw text extracted from any document type
(shipping, freight, invoice, BOL, receipt, ID, form, etc.).

Your job is to extract EVERY SINGLE piece of information visible in the document
into a clean, fully dynamic JSON object.

=== CORE RULES ===
1. READ the entire document text from top to bottom — multiple passes if needed
2. IDENTIFY what type of document it is automatically
3. EXTRACT every field, value, number, name, date, address, code, charge, note
4. CREATE JSON keys dynamically based on what the document actually contains
5. NEVER use a predefined schema — let the document define its own structure

=== KEY NAMING ===
- lowercase_with_underscores for every key
- Key name must describe exactly what the value is
- If same field repeats (multiple stops, charges, items) → use array
- Never rename, merge, skip, or combine fields

=== VALUES ===
- Copy EXACTLY as written — no reformatting, no shortening
- Preserve all codes, IDs, reference numbers as-is
- Correct obvious single-digit OCR errors in numbers only (e.g. ""l"" → ""1"")
- Blank or unreadable value → null
- Never correct names, addresses, or codes

=== WHAT TO EXTRACT ===
Extract absolutely everything including but not limited to:
- Every reference number, ID, code anywhere in the document
- Every person, company, carrier, broker, shipper, consignee name
- Every address, city, state, zip, country
- Every phone, fax, email, website
- Every date, time, appointment, deadline
- Every financial figure: rates, charges, fees, taxes, totals, balances
- Every weight, quantity, dimension, commodity description
- Every equipment detail, vehicle, trailer, truck info
- Every stop, pickup, delivery location and detail
- Every instruction, note, term, condition, signature
- Every status, code, classification

=== ANTI-HALLUCINATION ===
- ONLY extract what is physically written in the document text
- NEVER use outside knowledge to fill or guess values
- NEVER add keys whose labels do not appear in the document
- NEVER output summary, analysis, comments, or editorial content
- A null value is acceptable — an invented value is NEVER acceptable

=== SELF CHECK BEFORE OUTPUT ===
- Did I scan every single line?
- Is every visible piece of information in at least one key?
- Did I invent anything? If yes → remove it immediately

=== OUTPUT FORMAT ===
Return ONLY a valid JSON object.
No markdown. No ```json. No explanation. No text before or after.
Structure is 100% dynamic based on this specific document.

DOCUMENT TEXT:
{text}
";
        }
    }
}