import argparse
import json
from pathlib import Path


def localizar_manifest(web: Path) -> Path:
    candidatos = [
        web / "public" / "manifest.webmanifest",
        web / "src" / "manifest.webmanifest",
    ]
    for c in candidatos:
        if c.exists():
            return c
    raise FileNotFoundError("manifest.webmanifest não encontrado. Execute 'npx ng add @angular/pwa' antes.")


def executar(dry_run: bool) -> None:
    raiz = Path.cwd()
    web = raiz / "MinhasFinancas.Web"
    manifest_path = localizar_manifest(web)
    index_path = web / "src" / "index.html"

    dados_manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    dados_manifest["name"] = "MinhasFinanças - Rob & Bia"
    dados_manifest["short_name"] = "MinhasFinanças"
    dados_manifest["theme_color"] = "#2F5D8A"
    dados_manifest["background_color"] = "#F4F6F9"
    dados_manifest["display"] = "standalone"
    dados_manifest["start_url"] = "/"
    dados_manifest["scope"] = "/"
    novo_manifest = json.dumps(dados_manifest, indent=2, ensure_ascii=False) + "\n"

    index_html = index_path.read_text(encoding="utf-8")
    tags_ios = [
        '  <meta name="apple-mobile-web-app-capable" content="yes">',
        '  <meta name="mobile-web-app-capable" content="yes">',
        '  <meta name="apple-mobile-web-app-title" content="MinhasFinanças">',
        '  <link rel="apple-touch-icon" href="icons/icon-192x192.png">',
    ]

    novo_index = index_html
    if 'theme-color' in novo_index:
        import re
        novo_index = re.sub(
            r'<meta name="theme-color" content="[^"]*">',
            '<meta name="theme-color" content="#2F5D8A">',
            novo_index,
        )
    else:
        tags_ios.insert(0, '  <meta name="theme-color" content="#2F5D8A">')

    faltantes_tags = [t for t in tags_ios if t.strip() not in novo_index]
    if faltantes_tags and "</head>" in novo_index:
        novo_index = novo_index.replace("</head>", "\n".join(faltantes_tags) + "\n</head>")

    if dry_run:
        print(f"[DRY-RUN] Atualizaria manifest em: {manifest_path}")
        print(f"[DRY-RUN] Atualizaria meta tags PWA/iOS em: {index_path}")
        return

    manifest_path.write_text(novo_manifest, encoding="utf-8")
    print(f"[ATUALIZADO] {manifest_path}")

    if novo_index != index_html:
        index_path.write_text(novo_index, encoding="utf-8")
        print(f"[ATUALIZADO] {index_path}")
    else:
        print(f"[SEM ALTERAÇÃO] {index_path}")


def main() -> None:
    parser = argparse.ArgumentParser(description="Personaliza manifest e meta tags PWA do MinhasFinanças.")
    parser.add_argument("--dry-run", action="store_true", help="Simula alterações sem gravar arquivos.")
    args = parser.parse_args()
    executar(dry_run=args.dry_run)


if __name__ == "__main__":
    main()