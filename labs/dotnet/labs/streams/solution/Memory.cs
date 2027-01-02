// lab:begin Step 12, from memory. Write Memory.Attachment(text). Return a readable MemoryStream at byte zero containing exactly the UTF-8 text without a preamble. The caller owns it.
public static class Memory
{
    public static MemoryStream Attachment(string text) => new(System.Text.Encoding.UTF8.GetBytes(text));
}
// lab:end
