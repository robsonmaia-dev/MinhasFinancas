export type TipoAmbiente = 'Producao' | 'Homologacao';
export type TipoLancamentoModal = 'despesa' | 'cartao' | 'receita' | 'transferencia';

export interface UsuarioDto {
  id: string;
  nome: string;
  email: string;
  admin: boolean;
  podeUsarHomologacao: boolean;
  ativo: boolean;
  criadoEm: string;
}

export interface LoginResponse {
  accessToken: string;
  accessExpiraEmUtc: string;
  refreshToken: string;
  refreshExpiraEmUtc: string;
  usuario: UsuarioDto;
}

export interface ContaDto {
  id: string;
  nome: string;
  saldo: number;
  permiteSaldoNegativo: boolean;
}

export interface CategoriaDto {
  id: string;
  nome: string;
  metaMensal: number | null;
  ativa: boolean;
}

export interface CartaoDto {
  id: string;
  nome: string;
  limite: number;
  limiteDisponivel: number;
  diaFechamento: number;
  diaVencimento: number;
  contaPagamentoPadraoId: string | null;
}

export interface LancamentoFaturaDto {
  transacaoId: string;
  descricao: string;
  valor: number;
  dataCompra: string;
  estaPago: boolean;
  numeroParcela: number | null;
  totalParcelas: number | null;
  categoriaNome: string;
}

export interface FaturaCartaoDto {
  id: string;
  cartaoId: string;
  ano: number;
  mes: number;
  dataFechamento: string;
  dataVencimento: string;
  status: string;
  valorTotal: number;
  valorPago: number | null;
  dataPagamento: string | null;
  lancamentos: LancamentoFaturaDto[];
}

export interface TransacaoDto {
  id: string;
  descricao: string;
  valor: number;
  data: string;
  tipo: string;
  metodoPagamento: string;
  estaPago: boolean;
  categoriaNome: string;
  contaId: string | null;
  cartaoId: string | null;
  faturaId: string | null;
  numeroParcela: number | null;
  totalParcelas: number | null;
  dataCompraOriginal: string | null;
  grupoParcelamentoId: string | null;
  despesaRecorrenteId: string | null;
}

export interface ListarTransacoesDoMesResponse {
  jaPago: TransacaoDto[];
  pendente: TransacaoDto[];
}

export interface TransferenciaDto {
  id: string;
  descricao: string;
  valor: number;
  data: string;
  contaOrigemId: string;
  contaDestinoId: string;
}

export interface DespesaRecorrenteDto {
  id: string;
  descricao: string;
  valorEstimado: number;
  diaVencimento: number;
  categoriaId: string | null;
  contaPadraoId: string | null;
  metodo: string;
  cartaoPadraoId: string | null;
  ativa: boolean;
  totalParcelas: number | null;
  anoInicio: number | null;
  mesInicio: number | null;
  tipo: string;
}

export interface GerarDespesasDoMesResponse {
  quantidadeGerada: number;
  quantidadeIgnoradaPorDuplicidade: number;
  transacoesGeradasIds: string[];
  quantidadeDespesasGeradas: number;
  quantidadeReceitasGeradas: number;
}

export interface MovimentacaoInvestimentoDto {
  id: string;
  data: string;
  valor: number;
  tipo: string;
  contaId: string | null;
  observacao: string | null;
}

export interface InvestimentoDto {
  id: string;
  nome: string;
  descricao: string | null;
  valorInicial: number;
  totalAportado: number;
  totalResgatado: number;
  valorInvestidoLiquido: number;
  saldoAtual: number;
  rendimentoAcumulado: number;
  meta: number | null;
  dataMeta: string | null;
  aporteMensalSugerido: number | null;
  movimentacoes: MovimentacaoInvestimentoDto[];
}

export interface ParcelaDividaDto {
  id: string;
  numeroParcela: number;
  dataVencimentoOriginal: string;
  valorOriginal: number;
  status: string;
  valorPago: number | null;
  valorDesconto: number | null;
  valorAcrescimo: number | null;
  dataPagamento: string | null;
}

export interface DividaDto {
  id: string;
  nome: string;
  valorTotalComJuros: number;
  valorRealSemJuros: number;
  jurosTotaisPrevistos: number;
  saldoDevedorRealAtual: number | null;
  saldoDevedorContratualRestante: number;
  totalJaPago: number;
  totalEconomizadoEmDescontos: number;
  totalParcelas: number;
  parcelasPagas: number;
  valorParcela: number;
  parcelas: ParcelaDividaDto[];
}

export interface SaldoContaResumoDto {
  contaId: string;
  nome: string;
  saldo: number;
  permiteSaldoNegativo: boolean;
}

export interface ResumoCartaoDto {
  cartaoId: string;
  nome: string;
  limiteTotal: number;
  limiteDisponivel: number;
  valorFaturaNoMes: number;
  statusFaturaNoMes: string;
}

export interface MetaCategoriaResumoDto {
  categoriaId: string;
  categoriaNome: string;
  metaMensal: number;
  gastoNoMes: number;
  restante: number;
}

export interface ObterResumoMensalResponse {
  totalReceitas: number;
  totalDespesas: number;
  superavit: number;
  saldoDisponivelReal: number;
  receitasRecebidas: number;
  receitasPendentes: number;
  despesasPagasEmConta: number;
  despesasPendentesEmConta: number;
  faturasCartaoNoMes: number;
  faturasCartaoPagasNoMes: number;
  faturasCartaoPendentesNoMes: number;
  saldoTotalContas: number;
  saldoFimDoMesProjetado: number;
  saldoFimDoMesComMetas: number;
  totalInvestidoReserva: number;
  patrimonioTotal: number;
  saldosPorConta: SaldoContaResumoDto[];
  resumoCartoes: ResumoCartaoDto[];
  metasCategorias: MetaCategoriaResumoDto[];
  contasPendentesProximoMes: number;
  faturasCartaoProximoMes: number;
}

export interface ResumoMesAnualDto {
  mes: number;
  receitas: number;
  despesas: number;
  resultado: number;
  despesaProjetadaComMetas: number;
  despesaProjetadaComMedia: number;
}

export interface MesValorCategoriaDto {
  mes: number;
  valor: number;
}

export interface CategoriaAnualDto {
  categoriaId: string | null;
  categoriaNome: string;
  metaMensal: number | null;
  totalAnual: number;
  mediaMensal: number;
  valoresPorMes: MesValorCategoriaDto[];
  mediaAnualAnoAnterior: number;
  mediaAcumuladaPorMes: MesValorCategoriaDto[];
  ativa: boolean;
}

export interface RelatorioAnualResponse {
  ano: number;
  mesesConsideradosNaMedia: number;
  totalReceitasAnual: number;
  totalDespesasAnual: number;
  resultadoAnual: number;
  meses: ResumoMesAnualDto[];
  categorias: CategoriaAnualDto[];
}

export interface ProjecaoMensalDividaDto {
  ano: number;
  mes: number;
  quantidadeParcelas: number;
  valorTotalPrevisto: number;
}

export interface RelatorioDividasResponse {
  quantidadeDividas: number;
  totalComJuros: number;
  totalSemJuros: number;
  totalJurosPrevistos: number;
  totalJaPago: number;
  totalEconomizadoEmDescontos: number;
  saldoDevedorContratualTotal: number;
  saldoDevedorRealInformadoTotal: number;
  projecaoProximos12Meses: ProjecaoMensalDividaDto[];
}
