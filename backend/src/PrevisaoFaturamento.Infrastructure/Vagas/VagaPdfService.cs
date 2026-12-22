using PrevisaoFaturamento.Application.Vagas;
using PrevisaoFaturamento.Domain.Vagas;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaPdfService : IVagaPdfService
{
    // Paleta DS SysTech (Light Blue Glass)
    private const string CorAzulMarcaHex = "#0B5FFF";
    private const string CorVerdeMarcaHex = "#22C55E";
    private const string CorAzulGeloHex = "#EFF6FF";
    private const string CorAzulSuaveHex = "#DBEAFE";
    private const string CorBordaAzulHex = "#BFDBFE";
    private const string CorCabecalhoTabelaHex = "#F8FAFC";

    // Destaques funcionais da guarita
    private const string CorPcdHex = "#FEF08A";
    private const string CorPcdBordaHex = "#FDE047";
    private const string CorCargaHex = "#FED7AA";
    private const string CorCargaBordaHex = "#FDBA74";
    private const string CorBordaGradeHex = "#CBD5E1";

    // Texto
    private const string CorTextoPrincipalHex = "#0F172A";
    private const string CorTextoSecundarioHex = "#475569";
    private const string CorTextoSuaveHex = "#64748B";

    // Altura útil aproximada do A4 (841.9pt - margens - cabeçalho - rodapé)
    private const float AlturaUtilPaginaPt = 730f;
    private const int CapacidadePesoPorPagina = 54;

    static VagaPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GerarPdfConsolidado(PainelVagasResponse painel)
    {
        var dataEmissao = DateTime.Now.ToString("dd/MM/yyyy 'às' HH:mm");
        var paginas = DistribuirEmPaginas(painel.Consolidado);

        var documento = Document.Create(container =>
        {
            if (paginas.Count == 0)
            {
                container.Page(page =>
                {
                    ConfigurarPaginaBase(page, painel, dataEmissao, fonteBase: 9f);
                    page.Content()
                        .AlignMiddle()
                        .AlignCenter()
                        .Background(CorAzulGeloHex)
                        .Border(0.75f)
                        .BorderColor(CorBordaAzulHex)
                        .PaddingVertical(16)
                        .PaddingHorizontal(24)
                        .Text("Nenhuma vaga cadastrada para esta operação.")
                        .FontSize(10.5f)
                        .SemiBold()
                        .FontColor(CorTextoSecundarioHex);
                });
                return;
            }

            foreach (var gruposDaPagina in paginas)
            {
                var (fonteLinha, paddingVertical, espacamentoGrupos) = CalcularDensidadePagina(
                    gruposDaPagina
                );

                container.Page(page =>
                {
                    ConfigurarPaginaBase(page, painel, dataEmissao, fonteLinha);

                    page.Content()
                        .Column(col =>
                        {
                            col.Spacing(espacamentoGrupos);

                            foreach (var grupo in gruposDaPagina)
                            {
                                col.Item()
                                    .Border(0.75f)
                                    .BorderColor(CorBordaAzulHex)
                                    .Column(sec =>
                                    {
                                        // Faixa de título do pavimento (preserva cor dinâmica + acento DS)
                                        sec.Item()
                                            .Background(grupo.CorFundoHex)
                                            .BorderBottom(0.6f)
                                            .BorderColor(CorBordaGradeHex)
                                            .Row(r =>
                                            {
                                                // Barra de acento azul da marca à esquerda
                                                r.ConstantItem(3.5f).Background(CorAzulMarcaHex);

                                                r.RelativeItem()
                                                    .PaddingVertical(3.2f)
                                                    .PaddingHorizontal(7)
                                                    .Row(inner =>
                                                    {
                                                        inner.ConstantItem(78);

                                                        inner
                                                            .RelativeItem()
                                                            .AlignCenter()
                                                            .AlignMiddle()
                                                            .Text(grupo.Localizacao)
                                                            .Bold()
                                                            .FontSize(fonteLinha + 1.1f)
                                                            .FontColor(CorTextoPrincipalHex);

                                                        // Cápsula branca de contagem (igual à tela web)
                                                        inner
                                                            .ConstantItem(78)
                                                            .AlignRight()
                                                            .AlignMiddle()
                                                            .Background(Colors.White)
                                                            .Border(0.5f)
                                                            .BorderColor(CorBordaAzulHex)
                                                            .PaddingVertical(1.2f)
                                                            .PaddingHorizontal(5)
                                                            .Text($"{grupo.TotalVagas} vaga(s)")
                                                            .FontSize(
                                                                Math.Max(6.5f, fonteLinha - 1f)
                                                            )
                                                            .Bold()
                                                            .FontColor(CorAzulMarcaHex);
                                                    });
                                            });

                                        // Tabela do pavimento
                                        sec.Item()
                                            .Table(table =>
                                            {
                                                table.ColumnsDefinition(columns =>
                                                {
                                                    columns.ConstantColumn(56);
                                                    columns.ConstantColumn(80);
                                                    columns.RelativeColumn(2.6f);
                                                    columns.RelativeColumn(1.7f);
                                                });

                                                table.Header(header =>
                                                {
                                                    IContainer EstiloCabecalho(IContainer c) =>
                                                        c.Background(CorCabecalhoTabelaHex)
                                                            .BorderBottom(0.6f)
                                                            .BorderColor(CorBordaAzulHex)
                                                            .BorderRight(0.4f)
                                                            .BorderColor(CorBordaGradeHex)
                                                            .PaddingVertical(2.6f)
                                                            .PaddingHorizontal(4);

                                                    var fonteCabecalho = Math.Max(
                                                        6.8f,
                                                        fonteLinha - 0.6f
                                                    );

                                                    header
                                                        .Cell()
                                                        .Element(EstiloCabecalho)
                                                        .AlignCenter()
                                                        .Text("LOCALIZAÇÃO")
                                                        .Bold()
                                                        .FontSize(fonteCabecalho)
                                                        .FontColor(CorTextoSecundarioHex);
                                                    header
                                                        .Cell()
                                                        .Element(EstiloCabecalho)
                                                        .AlignCenter()
                                                        .Text("SALA")
                                                        .Bold()
                                                        .FontSize(fonteCabecalho)
                                                        .FontColor(CorTextoSecundarioHex);
                                                    header
                                                        .Cell()
                                                        .Element(EstiloCabecalho)
                                                        .Text("EMPRESA")
                                                        .Bold()
                                                        .FontSize(fonteCabecalho)
                                                        .FontColor(CorTextoSecundarioHex);
                                                    header
                                                        .Cell()
                                                        .Element(c =>
                                                            c.Background(CorCabecalhoTabelaHex)
                                                                .BorderBottom(0.6f)
                                                                .BorderColor(CorBordaAzulHex)
                                                                .PaddingVertical(2.6f)
                                                                .PaddingHorizontal(4)
                                                        )
                                                        .AlignCenter()
                                                        .Text("VAGAS")
                                                        .Bold()
                                                        .FontSize(fonteCabecalho)
                                                        .FontColor(CorTextoSecundarioHex);
                                                });

                                                foreach (var linha in grupo.Linhas)
                                                {
                                                    var fundoLinha = linha.Tipo switch
                                                    {
                                                        TipoVaga.PcD => CorPcdHex,
                                                        TipoVaga.CargaDescarga => CorCargaHex,
                                                        _ => grupo.CorFundoHex,
                                                    };

                                                    var destaque =
                                                        linha.Tipo
                                                        is TipoVaga.PcD
                                                            or TipoVaga.CargaDescarga;

                                                    IContainer Celula(IContainer c) =>
                                                        c.Background(fundoLinha)
                                                            .Border(0.4f)
                                                            .BorderColor(CorBordaGradeHex)
                                                            .PaddingVertical(paddingVertical)
                                                            .PaddingHorizontal(4.5f)
                                                            .AlignMiddle();

                                                    void AdicionarCelula(
                                                        string texto,
                                                        bool centralizado = false,
                                                        bool semiBoldPadrao = false
                                                    )
                                                    {
                                                        var cell = table.Cell().Element(Celula);
                                                        var alvo = centralizado
                                                            ? cell.AlignCenter()
                                                            : cell;
                                                        var span = alvo.Text(texto)
                                                            .FontSize(fonteLinha)
                                                            .FontColor(CorTextoPrincipalHex);

                                                        if (destaque)
                                                            span.Bold();
                                                        else if (semiBoldPadrao)
                                                            span.SemiBold();
                                                    }

                                                    AdicionarCelula(
                                                        linha.Localizacao,
                                                        centralizado: true
                                                    );
                                                    AdicionarCelula(
                                                        linha.Sala,
                                                        centralizado: true,
                                                        semiBoldPadrao: true
                                                    );
                                                    AdicionarCelula(linha.Empresa);
                                                    AdicionarCelula(
                                                        linha.VagasIntervalo,
                                                        centralizado: true,
                                                        semiBoldPadrao: true
                                                    );
                                                }
                                            });
                                    });
                            }
                        });
                });
            }
        });

        return documento.GeneratePdf();
    }

    private static void ConfigurarPaginaBase(
        PageDescriptor page,
        PainelVagasResponse painel,
        string dataEmissao,
        float fonteBase
    )
    {
        page.Size(PageSizes.A4);
        page.MarginHorizontal(0.7f, Unit.Centimetre);
        page.MarginVertical(0.6f, Unit.Centimetre);
        page.PageColor(Colors.White);
        page.DefaultTextStyle(x => x.FontSize(fonteBase).FontColor(CorTextoPrincipalHex));

        // ============================================================
        // HEADER — Estilo Light Blue Glass (DS SysTech)
        // ============================================================
        page.Header()
            .PaddingBottom(6)
            .Element(headerBox =>
            {
                headerBox
                    .Background(CorAzulGeloHex)
                    .Border(0.75f)
                    .BorderColor(CorBordaAzulHex)
                    .Row(root =>
                    {
                        // Faixa vertical azul da marca
                        root.ConstantItem(3.5f).Background(CorAzulMarcaHex);

                        root.RelativeItem()
                            .PaddingVertical(5.5f)
                            .PaddingHorizontal(8)
                            .Row(row =>
                            {
                                // Mini-selo DS SysTech (fiel à logo do header web)
                                row.ConstantItem(30).AlignMiddle().Element(DesenharSeloDs);

                                row.ConstantItem(8);

                                // Título + Badges de resumo
                                row.RelativeItem()
                                    .AlignMiddle()
                                    .Column(col =>
                                    {
                                        col.Spacing(2.5f);

                                        col.Item()
                                            .Text($"Mapa de Vagas — {painel.NomeUnidade}")
                                            .FontSize(12.5f)
                                            .Bold()
                                            .FontColor(CorTextoPrincipalHex);

                                        col.Item()
                                            .Row(badges =>
                                            {
                                                badges.Spacing(4);

                                                AdicionarBadge(
                                                    badges,
                                                    $"Total: {painel.Resumo.TotalVagas}",
                                                    Colors.White,
                                                    CorBordaAzulHex,
                                                    CorAzulMarcaHex
                                                );
                                                AdicionarBadge(
                                                    badges,
                                                    $"PcD: {painel.Resumo.TotalPcd}",
                                                    CorPcdHex,
                                                    CorPcdBordaHex,
                                                    "#854D0E"
                                                );
                                                AdicionarBadge(
                                                    badges,
                                                    $"Carga: {painel.Resumo.TotalCargaDescarga}",
                                                    CorCargaHex,
                                                    CorCargaBordaHex,
                                                    "#9A3412"
                                                );
                                                AdicionarBadge(
                                                    badges,
                                                    $"Rotativas: {painel.Resumo.TotalRotativas}",
                                                    CorAzulSuaveHex,
                                                    CorBordaAzulHex,
                                                    "#1E40AF"
                                                );
                                            });
                                    });

                                // Data de emissão em cápsula discreta
                                row.ConstantItem(108)
                                    .AlignRight()
                                    .AlignMiddle()
                                    .Background(Colors.White)
                                    .Border(0.5f)
                                    .BorderColor(CorBordaAzulHex)
                                    .PaddingVertical(3)
                                    .PaddingHorizontal(6)
                                    .Column(dtCol =>
                                    {
                                        dtCol
                                            .Item()
                                            .AlignRight()
                                            .Text("EMITIDO EM")
                                            .FontSize(5.8f)
                                            .Bold()
                                            .FontColor(CorTextoSuaveHex);
                                        dtCol
                                            .Item()
                                            .AlignRight()
                                            .Text(dataEmissao)
                                            .FontSize(6.8f)
                                            .SemiBold()
                                            .FontColor(CorTextoSecundarioHex);
                                    });
                            });
                    });
            });

        // ============================================================
        // FOOTER — Marca + Legenda + Paginação
        // ============================================================
        page.Footer()
            .PaddingTop(4)
            .BorderTop(0.6f)
            .BorderColor(CorBordaAzulHex)
            .PaddingTop(3.5f)
            .Row(row =>
            {
                row.RelativeItem()
                    .AlignMiddle()
                    .Text(text =>
                    {
                        text.DefaultTextStyle(x => x.FontSize(6.8f).FontColor(CorTextoSuaveHex));
                        text.Span("DS SysTech").Bold().FontColor(CorAzulMarcaHex);
                        text.Span(" — Gestão Operacional e Controle de Vagas");
                    });

                // Legenda rápida dos destaques de linha
                row.AutoItem()
                    .AlignMiddle()
                    .PaddingHorizontal(10)
                    .Row(leg =>
                    {
                        leg.Spacing(6);
                        AdicionarItemLegenda(leg, CorPcdHex, CorPcdBordaHex, "PcD");
                        AdicionarItemLegenda(leg, CorCargaHex, CorCargaBordaHex, "Carga/Descarga");
                    });

                row.ConstantItem(78)
                    .AlignRight()
                    .AlignMiddle()
                    .Text(text =>
                    {
                        text.DefaultTextStyle(x => x.FontSize(6.8f).FontColor(CorTextoSuaveHex));
                        text.Span("Página ");
                        text.CurrentPageNumber().SemiBold().FontColor(CorTextoSecundarioHex);
                        text.Span(" de ");
                        text.TotalPages().SemiBold().FontColor(CorTextoSecundarioHex);
                    });
            });
    }

    private static void DesenharSeloDs(IContainer container)
    {
        container
            .Height(30)
            .Background(Colors.White)
            .Border(0.75f)
            .BorderColor(CorBordaAzulHex)
            .PaddingVertical(2.5f)
            .PaddingHorizontal(3)
            .Column(col =>
            {
                col.Item()
                    .AlignCenter()
                    .Text("DS")
                    .Bold()
                    .FontSize(11.5f)
                    .FontColor(CorAzulMarcaHex);

                col.Item()
                    .PaddingTop(1)
                    .AlignCenter()
                    .Row(bars =>
                    {
                        bars.Spacing(2);
                        bars.ConstantItem(3.5f).AlignBottom().Height(2.5f).Background("#86EFAC");
                        bars.ConstantItem(3.5f).AlignBottom().Height(4.2f).Background("#4ADE80");
                        bars.ConstantItem(3.5f)
                            .AlignBottom()
                            .Height(6f)
                            .Background(CorVerdeMarcaHex);
                    });
            });
    }

    private static void AdicionarBadge(
        RowDescriptor row,
        string texto,
        string corFundo,
        string corBorda,
        string corTexto
    )
    {
        row.AutoItem()
            .Background(corFundo)
            .Border(0.5f)
            .BorderColor(corBorda)
            .PaddingVertical(1.3f)
            .PaddingHorizontal(5)
            .Text(texto)
            .FontSize(6.8f)
            .SemiBold()
            .FontColor(corTexto);
    }

    private static void AdicionarItemLegenda(
        RowDescriptor row,
        string corFundo,
        string corBorda,
        string rotulo
    )
    {
        row.AutoItem()
            .Row(item =>
            {
                item.Spacing(3);
                item.ConstantItem(7)
                    .AlignMiddle()
                    .Height(7)
                    .Background(corFundo)
                    .Border(0.5f)
                    .BorderColor(corBorda);
                item.AutoItem()
                    .AlignMiddle()
                    .Text(rotulo)
                    .FontSize(6.5f)
                    .FontColor(CorTextoSuaveHex);
            });
    }

    /// <summary>
    /// Agrupa pavimentos completos por folha para fechar em 2–3 páginas sem quebrar tabelas ao meio.
    /// </summary>
    private static List<List<GrupoLocalizacaoResponse>> DistribuirEmPaginas(
        IReadOnlyList<GrupoLocalizacaoResponse> grupos
    )
    {
        var paginas = new List<List<GrupoLocalizacaoResponse>>();
        var paginaAtual = new List<GrupoLocalizacaoResponse>();
        var pesoAtual = 0;

        foreach (var grupo in grupos)
        {
            var pesoGrupo = EstimarPesoGrupo(grupo);

            if (paginaAtual.Count > 0 && pesoAtual + pesoGrupo > CapacidadePesoPorPagina)
            {
                paginas.Add(paginaAtual);
                paginaAtual = [];
                pesoAtual = 0;
            }

            paginaAtual.Add(grupo);
            pesoAtual += pesoGrupo;
        }

        if (paginaAtual.Count > 0)
            paginas.Add(paginaAtual);

        return paginas;
    }

    private static int EstimarPesoGrupo(GrupoLocalizacaoResponse grupo)
    {
        var quebrasEstimadas = grupo.Linhas.Count(l =>
            l.Empresa.Length > 44 || l.VagasIntervalo.Length > 34
        );

        // 4 linhas equivalentes para faixa do pavimento + cabeçalho da tabela + espaçamento
        return grupo.Linhas.Count + quebrasEstimadas + 4;
    }

    /// <summary>
    /// Ajusta fonte e padding vertical para preencher ~92% da altura útil do A4 sem estourar para outra folha.
    /// </summary>
    private static (
        float FonteLinha,
        float PaddingVertical,
        float EspacamentoGrupos
    ) CalcularDensidadePagina(List<GrupoLocalizacaoResponse> grupos)
    {
        var totalLinhas = Math.Max(1, grupos.Sum(g => g.Linhas.Count));
        var quebrasExtras = grupos.Sum(g =>
            g.Linhas.Count(l => l.Empresa.Length > 44 || l.VagasIntervalo.Length > 34)
        );
        var linhasEfetivas = totalLinhas + quebrasExtras;

        var fonte = linhasEfetivas switch
        {
            <= 30 => 9.5f,
            <= 42 => 8.8f,
            <= 52 => 8.0f,
            _ => 7.5f,
        };

        var espacamentoGrupos = grupos.Count > 1 ? 8f : 0f;
        var alturaCabecalhos =
            grupos.Count * 33f + Math.Max(0, grupos.Count - 1) * espacamentoGrupos;
        var alturaDisponivelDados = AlturaUtilPaginaPt - alturaCabecalhos;
        var alturaTextoPorLinha = fonte * 1.25f;

        var alturaAlvoDados = alturaDisponivelDados * 0.92f;
        var paddingIdeal =
            ((alturaAlvoDados - linhasEfetivas * alturaTextoPorLinha) / totalLinhas - 0.5f) / 2f;
        var paddingVertical = Math.Clamp(paddingIdeal, 1.2f, 5.2f);

        return (fonte, paddingVertical, espacamentoGrupos);
    }
}
