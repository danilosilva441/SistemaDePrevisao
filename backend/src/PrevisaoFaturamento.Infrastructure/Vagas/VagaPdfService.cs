using PrevisaoFaturamento.Application.Vagas;
using PrevisaoFaturamento.Domain.Vagas;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaPdfService : IVagaPdfService
{
    private const string CorPcdHex = "#FEF08A";
    private const string CorCargaHex = "#FED7AA";
    private const string CorBordaHex = "#94A3B8";

    // Altura útil aproximada do A4 (841.9pt - margens - cabeçalho - rodapé)
    private const float AlturaUtilPaginaPt = 760f;
    private const int CapacidadePesoPorPagina = 56;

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
                    page.Content().AlignMiddle().AlignCenter()
                        .Text("Nenhuma vaga cadastrada para esta operação.")
                        .FontSize(11).FontColor("#64748B");
                });
                return;
            }

            foreach (var gruposDaPagina in paginas)
            {
                var (fonteLinha, paddingVertical, espacamentoGrupos) = CalcularDensidadePagina(gruposDaPagina);

                container.Page(page =>
                {
                    ConfigurarPaginaBase(page, painel, dataEmissao, fonteLinha);

                    page.Content().Column(col =>
                    {
                        col.Spacing(espacamentoGrupos);

                        foreach (var grupo in gruposDaPagina)
                        {
                            col.Item().Column(sec =>
                            {
                                // Faixa de título do pavimento
                                sec.Item()
                                    .Background(grupo.CorFundoHex)
                                    .Border(0.6f).BorderColor(CorBordaHex)
                                    .PaddingVertical(2.5f).PaddingHorizontal(6)
                                    .Row(r =>
                                    {
                                        r.ConstantItem(90);
                                        r.RelativeItem().AlignCenter()
                                            .Text(grupo.Localizacao)
                                            .Bold().FontSize(fonteLinha + 1.2f).FontColor("#0F172A");
                                        r.ConstantItem(90).AlignRight().AlignMiddle()
                                            .Text($"{grupo.TotalVagas} vaga(s)")
                                            .FontSize(fonteLinha - 0.5f).SemiBold().FontColor("#334155");
                                    });

                                // Tabela do pavimento
                                sec.Item().Table(table =>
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
                                            c.Background(grupo.CorFundoHex)
                                             .Border(0.5f).BorderColor(CorBordaHex)
                                             .PaddingVertical(2.5f).PaddingHorizontal(4);

                                        header.Cell().Element(EstiloCabecalho).AlignCenter()
                                            .Text("Localização").Bold().FontSize(fonteLinha);
                                        header.Cell().Element(EstiloCabecalho).AlignCenter()
                                            .Text("Sala").Bold().FontSize(fonteLinha);
                                        header.Cell().Element(EstiloCabecalho)
                                            .Text("Empresa").Bold().FontSize(fonteLinha);
                                        header.Cell().Element(EstiloCabecalho).AlignCenter()
                                            .Text("Vagas").Bold().FontSize(fonteLinha);
                                    });

                                    foreach (var linha in grupo.Linhas)
                                    {
                                        var fundoLinha = linha.Tipo switch
                                        {
                                            TipoVaga.PcD => CorPcdHex,
                                            TipoVaga.CargaDescarga => CorCargaHex,
                                            _ => grupo.CorFundoHex
                                        };

                                        var destaque = linha.Tipo is TipoVaga.PcD or TipoVaga.CargaDescarga;

                                        IContainer Celula(IContainer c) =>
                                            c.Background(fundoLinha)
                                             .Border(0.45f).BorderColor(CorBordaHex)
                                             .PaddingVertical(paddingVertical)
                                             .PaddingHorizontal(4)
                                             .AlignMiddle();

                                        void AdicionarCelula(string texto, bool centralizado = false)
                                        {
                                            var cell = table.Cell().Element(Celula);
                                            var alvo = centralizado ? cell.AlignCenter() : cell;
                                            var span = alvo.Text(texto).FontSize(fonteLinha);
                                            if (destaque)
                                                span.Bold();
                                        }

                                        AdicionarCelula(linha.Localizacao, centralizado: true);
                                        AdicionarCelula(linha.Sala, centralizado: true);
                                        AdicionarCelula(linha.Empresa);
                                        AdicionarCelula(linha.VagasIntervalo, centralizado: true);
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
        float fonteBase)
    {
        page.Size(PageSizes.A4);
        page.MarginHorizontal(0.7f, Unit.Centimetre);
        page.MarginVertical(0.65f, Unit.Centimetre);
        page.PageColor(Colors.White);
        page.DefaultTextStyle(x => x.FontSize(fonteBase).FontColor("#0F172A"));

        page.Header().PaddingBottom(5).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text($"Vagas - {painel.NomeUnidade}")
                    .FontSize(13.5f).Bold().FontColor("#0F172A");

                col.Item().Text(
                    $"Total: {painel.Resumo.TotalVagas} vagas  |  " +
                    $"PcD: {painel.Resumo.TotalPcd}  |  " +
                    $"Carga/Descarga: {painel.Resumo.TotalCargaDescarga}  |  " +
                    $"Rotativas: {painel.Resumo.TotalRotativas}")
                    .FontSize(7.5f).FontColor("#475569");
            });

            row.ConstantItem(120).AlignRight().AlignMiddle()
                .Text($"Emitido em\n{dataEmissao}")
                .FontSize(7f).FontColor("#64748B").AlignRight();
        });

        page.Footer().PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text("DS SysTech — Gestão Operacional e Controle de Vagas")
                .FontSize(7f).FontColor("#64748B");

            row.ConstantItem(90).AlignRight().Text(text =>
            {
                text.DefaultTextStyle(x => x.FontSize(7f).FontColor("#64748B"));
                text.Span("Página ");
                text.CurrentPageNumber();
                text.Span(" de ");
                text.TotalPages();
            });
        });
    }

    /// <summary>
    /// Agrupa pavimentos completos por folha para fechar em 2–3 páginas sem quebrar tabelas ao meio.
    /// </summary>
    private static List<List<GrupoLocalizacaoResponse>> DistribuirEmPaginas(
        IReadOnlyList<GrupoLocalizacaoResponse> grupos)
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
            l.Empresa.Length > 44 || l.VagasIntervalo.Length > 34);

        // 4 linhas equivalentes para faixa do pavimento + cabeçalho da tabela + espaçamento
        return grupo.Linhas.Count + quebrasEstimadas + 4;
    }

    /// <summary>
    /// Ajusta fonte e padding vertical para preencher ~93% da altura útil do A4 sem estourar para outra folha.
    /// </summary>
    private static (float FonteLinha, float PaddingVertical, float EspacamentoGrupos) CalcularDensidadePagina(
        List<GrupoLocalizacaoResponse> grupos)
    {
        var totalLinhas = Math.Max(1, grupos.Sum(g => g.Linhas.Count));
        var quebrasExtras = grupos.Sum(g => g.Linhas.Count(l =>
            l.Empresa.Length > 44 || l.VagasIntervalo.Length > 34));
        var linhasEfetivas = totalLinhas + quebrasExtras;

        var fonte = linhasEfetivas switch
        {
            <= 30 => 9.5f,
            <= 42 => 8.8f,
            <= 52 => 8.0f,
            _ => 7.5f
        };

        var espacamentoGrupos = grupos.Count > 1 ? 8f : 0f;
        var alturaCabecalhos = grupos.Count * 31f + Math.Max(0, grupos.Count - 1) * espacamentoGrupos;
        var alturaDisponivelDados = AlturaUtilPaginaPt - alturaCabecalhos;
        var alturaTextoPorLinha = fonte * 1.25f;

        var alturaAlvoDados = alturaDisponivelDados * 0.93f;
        var paddingIdeal = ((alturaAlvoDados - linhasEfetivas * alturaTextoPorLinha) / totalLinhas - 0.5f) / 2f;
        var paddingVertical = Math.Clamp(paddingIdeal, 1.2f, 5.5f);

        return (fonte, paddingVertical, espacamentoGrupos);
    }
}
