namespace PrevisaoFaturamento.Application.Vagas;

public interface IVagaExcelService
{
    (List<RegistroImportadoExcel> Registros, int LinhasIgnoradas) LerPlanilha(Stream arquivoStream);
    byte[] GerarPlanilhaConsolidada(PainelVagasResponse painel);
}
