namespace PrevisaoFaturamento.Application.Vagas;

public interface IVagaPdfService
{
    byte[] GerarPdfConsolidado(PainelVagasResponse painel);
}
