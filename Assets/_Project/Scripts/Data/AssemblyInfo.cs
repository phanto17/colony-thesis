using System.Runtime.CompilerServices;

// Colony.Data: see Docs/Architecture.md for what belongs in this assembly.
[assembly: InternalsVisibleTo("Colony.Tests.EditMode")]

// The Editor tool that marks obstacles from the map is the only code that rewrites a map layout.
[assembly: InternalsVisibleTo("Colony.EditorTools")]
