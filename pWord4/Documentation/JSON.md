# JSON in pWord

Right-click a node and open **Export Node**. **Export to JSON** is the default keyed format. **Export to JSON rough** uses the original XML-derived format. **Import Node → from JSON** accepts either format and adds its roots under the selected node.

## JSON

The selected node supplies the key. Exporting the standard top-level `MASTER` container emits its children directly. A selected subtree keeps its own key.

```json
{
  "life": {
    "name": "life",
    "group": [
      { "name": "one", "path": null },
      { "name": "two", "path": "" }
    ]
  }
}
```

- A missing leaf value is `null`. An explicit empty string is `""`. Whitespace and date-like strings stay intact.
- A branch with its own nonempty value keeps it in `#text`. Empty branch text is omitted and imports as missing. Attributes use `@name` and namespace information uses `#namespace`.
- Repeated sibling names become arrays in encounter order, including repeated values. When grouping would change sibling order, `#order` records the original sequence of keys. For example, `["item", "other", "item"]` places the second item after other.
- A literal node name beginning with `@`, `#`, `?` or a backslash gets a leading backslash to distinguish it from metadata. Import removes that escape.

## JSON rough

This format keeps the XML declaration, selected root (including `MASTER`), attributes and XML text fields. Import keeps the root and uses each element’s own text. Earlier imports could append descendant text to the parent and duplicate values on later exports.

The legacy writer emits `""` for both missing and explicitly empty leaf text. The original XML load step discarded that distinction. Rough import continues to read both as missing. The legacy writer also groups repeated names into arrays without recording their positions relative to other keys. Rough import preserves the order available in the file. Use the default JSON format when those distinctions matter.
