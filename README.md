# ServiTec Caribe

Aplicación de escritorio para el centro de coordinación de ServiTec Caribe, empresa de mantenimiento técnico de equipos en hoteles de Punta Cana. Reemplaza las hojas de cálculo con órdenes de trabajo.

Proyecto de la Práctica Final Integradora de INF033. Autor: Javier.

## Stack

C# / .NET 9, WPF, CommunityToolkit.Mvvm 8.4.2, EF Core 9 + SQLite, LINQ y xUnit.

## Arquitectura

| Proyecto | Target | Responsabilidad | Depende de |
|---|---|---|---|
| `ServiTec.Dominio` | net9.0 | Entidades, reglas de negocio, capacidades de equipo y reglas de prioridad. Sin dependencias externas. | Nada |
| `ServiTec.Servicios` | net9.0 | Contratos, DTOs, servicios de aplicación, clases de acceso a datos `*CD`, `DbContext`, migraciones, eventos y registro de DI. | Dominio |
| `ServiTec.Presentacion` | net9.0 | Todos los ViewModels (CommunityToolkit.Mvvm). Al ser net9.0 sin `-windows`, no puede referenciar WPF. | Servicios |
| `ServiTec.Wpf` | net9.0-windows | Raíz de composición (`App`), `MainWindow`, vistas XAML, convertidores y estilos. | Presentacion, Servicios |
| `ServiTec.Pruebas` | net9.0 | Pruebas xUnit de dominio, servicios y ViewModels. | Dominio, Servicios, Presentacion |

Reglas clave:

- **Solo `ServiTec.Servicios` conoce EF Core** (y SQLite). Wpf únicamente llama a `AddServiTec(opciones)` en `App.xaml.cs`.
- **Los ViewModels están en un proyecto net9.0 sin WPF**, así que el compilador impide que usen controles y pueden reutilizarse en una futura app móvil.

```mermaid
flowchart LR
    Wpf[ServiTec.Wpf] --> Pres[ServiTec.Presentacion]
    Wpf --> Serv[ServiTec.Servicios]
    Pres --> Serv
    Serv --> Dom[ServiTec.Dominio]
    Pruebas[ServiTec.Pruebas] --> Dom
    Pruebas --> Serv
    Pruebas --> Pres
```

## Funcionalidad

Vistas (pestañas de `MainWindow`):

- **Órdenes de trabajo**: listado con filtro por estado; crear orden (hotel, equipo, tipo, descripción; la prioridad se calcula); asignar técnico, iniciar y cerrar (horas, repuestos y temperatura cuando el equipo la requiere). Las órdenes vencidas se resaltan.
- **Equipos por hotel**: selector de hotel y equipos con próximo mantenimiento, trasladable, en taller y si requiere certificación.
- **Reportes de fin de mes**: selector de año y mes con cuatro reportes:
  - Horas trabajadas por técnico.
  - Equipos con más fallas (top 10, según órdenes correctivas).
  - Costo de repuestos por hotel (versión EF Core y versión ADO.NET para comparar).
  - Órdenes vencidas, ordenadas por días de atraso.

Al cerrar una orden se publica un evento; el manejador actual simula el aviso al hotel escribiendo en un registro de notificaciones.

## Cómo ejecutar

Requisitos:

- Windows (la app WPF solo se ejecuta en Windows).
- SDK de .NET 9.
- Visual Studio 2022 17.12 o superior, o la CLI `dotnet`.

Desde la raíz del repositorio:

```bash
dotnet run --project src/ServiTec.Wpf
```

Al arrancar, la aplicación aplica las migraciones y, si la base está vacía, carga datos de ejemplo. Ambos archivos quedan en:

- Base de datos: `%LOCALAPPDATA%\ServiTec\servitec.db`
- Registro de notificaciones simuladas: `%LOCALAPPDATA%\ServiTec\notificaciones.log`

Para reiniciar los datos: cierre la aplicación y borre `servitec.db` (y, si existen, `servitec.db-shm` y `servitec.db-wal`). Al volver a abrirla se crea una base nueva con los datos de ejemplo.

## Pruebas

```bash
dotnet test
```

Son 99 pruebas:

- **Dominio**: transiciones de orden, certificación, temperatura, stock, próxima fecha y calculadora de prioridad.
- **Servicios**: sobre SQLite en memoria con migraciones reales, incluidos los reportes y EF Core frente a ADO.NET.
- **ViewModels**: con servicios falsos.

## Migraciones

Requiere la herramienta `dotnet-ef` (`dotnet tool install --global dotnet-ef --version 9.0.23`).

```bash
dotnet ef migrations add <Nombre> --project src/ServiTec.Servicios --output-dir Datos/Migraciones
```

## Documentación

- [`docs/ServiTec-Documento-Diseno.pdf`](docs/ServiTec-Documento-Diseno.pdf): documento de diseño completo (bloques A–G, tabla de eventos, ADR y diagramas).
- [`docs/2026-12-13-servitec-design.md`](docs/2026-12-13-servitec-design.md): diseño de origen en Markdown.
- [`docs/notas/`](docs/notas/): notas de los pasos 2 (persistencia) y 3 (presentación).

Para regenerar el PDF desde `docs/documento/`:

```bash
bash docs/herramientas/generar-pdf.sh
```

Requisitos: `pandoc`, Node.js y Google Chrome (o la ruta en la variable `CHROME`). La primera vez instala Mermaid solo.

## Estructura

```
ServiTecCaribe/
├── ServiTec.sln
├── docs/
│   ├── ServiTec-Documento-Diseno.pdf
│   ├── 2026-12-13-servitec-design.md
│   ├── documento/               # Fuente del PDF (capítulos 00–11)
│   ├── herramientas/            # generar-pdf.sh, estilo.css, filtro Mermaid
│   └── notas/
├── src/
│   ├── ServiTec.Dominio/        # Equipos, órdenes, prioridades, inventario, técnicos
│   ├── ServiTec.Servicios/      # Contratos, Datos (*CD, DbContext, Migraciones), Servicios, Eventos
│   ├── ServiTec.Presentacion/   # ViewModels
│   └── ServiTec.Wpf/            # App, MainWindow, Views, Convertidores
└── tests/
    └── ServiTec.Pruebas/        # Dominio, Presentacion, Servicios
```
