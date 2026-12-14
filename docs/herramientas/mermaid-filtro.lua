-- Filtro de pandoc: convierte bloques ```mermaid en <pre class="mermaid">.
-- Solo escapa & < > (lo minimo para HTML); Mermaid decodifica las entidades.
-- Asi los genericos de classDiagram (p. ej. ReglaPorTipoEquipo~T~) quedan intactos.
local function escapar(texto)
  return (texto:gsub("&", "&amp;"):gsub("<", "&lt;"):gsub(">", "&gt;"))
end

function CodeBlock(el)
  if el.classes:includes("mermaid") then
    return pandoc.RawBlock("html",
      '<pre class="mermaid">' .. escapar(el.text) .. '</pre>')
  end
  return nil
end
