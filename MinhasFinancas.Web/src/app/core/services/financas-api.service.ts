import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CartaoDto,
  CategoriaDto,
  ContaDto,
  DespesaRecorrenteDto,
  DividaDto,
  FaturaCartaoDto,
  GerarDespesasDoMesResponse,
  InvestimentoDto,
  ListarTransacoesDoMesResponse,
  ObterResumoMensalResponse,
  ParcelaDividaDto,
  RelatorioAnualResponse,
  RelatorioDividasResponse,
  TransferenciaDto,
  UsuarioDto
} from '../models/modelos';

@Injectable({ providedIn: 'root' })
export class FinancasApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  obterResumoMensal(ano: number, mes: number): Observable<ObterResumoMensalResponse> {
    return this.http.get<ObterResumoMensalResponse>(`${this.base}/api/dashboard/${ano}/${mes}`);
  }

  obterRelatorioAnual(ano: number): Observable<RelatorioAnualResponse> {
    return this.http.get<RelatorioAnualResponse>(`${this.base}/api/relatorios/anual/${ano}`);
  }

  obterRelatorioDividas(): Observable<RelatorioDividasResponse> {
    return this.http.get<RelatorioDividasResponse>(`${this.base}/api/relatorios/dividas`);
  }

  clonarProducaoParaHomologacao(): Observable<Record<string, number>> {
    return this.http.post<Record<string, number>>(`${this.base}/api/ambiente/clonar-homologacao`, {});
  }

  listarContas(): Observable<ContaDto[]> {
    return this.http.get<ContaDto[]>(`${this.base}/api/contas`);
  }

  criarConta(payload: { nome: string; saldoInicial: number; permiteSaldoNegativo: boolean }): Observable<ContaDto> {
    return this.http.post<ContaDto>(`${this.base}/api/contas`, payload);
  }

  editarConta(id: string, payload: { nome: string; permiteSaldoNegativo: boolean }): Observable<ContaDto> {
    return this.http.put<ContaDto>(`${this.base}/api/contas/${id}`, payload);
  }

  ajustarSaldoConta(id: string, payload: { novoSaldo: number; descricao: string; data: string }): Observable<unknown> {
    return this.http.post(`${this.base}/api/contas/${id}/ajustar-saldo`, payload);
  }

  listarCategorias(): Observable<CategoriaDto[]> {
    return this.http.get<CategoriaDto[]>(`${this.base}/api/categorias`);
  }

  criarCategoria(payload: { nome: string; metaMensal: number | null }): Observable<CategoriaDto> {
    return this.http.post<CategoriaDto>(`${this.base}/api/categorias`, payload);
  }

  editarCategoria(id: string, payload: { nome: string; metaMensal: number | null }): Observable<CategoriaDto> {
    return this.http.put<CategoriaDto>(`${this.base}/api/categorias/${id}`, payload);
  }

  desativarCategoria(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/categorias/${id}/desativar`, {});
  }

  reativarCategoria(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/categorias/${id}/reativar`, {});
  }

  listarCartoes(): Observable<CartaoDto[]> {
    return this.http.get<CartaoDto[]>(`${this.base}/api/cartoes`);
  }

  criarCartao(payload: {
    nome: string;
    limite: number;
    diaFechamento: number;
    diaVencimento: number;
    contaPagamentoPadraoId: string | null;
  }): Observable<CartaoDto> {
    return this.http.post<CartaoDto>(`${this.base}/api/cartoes`, payload);
  }

  editarCartao(
    id: string,
    payload: { nome: string; diaFechamento: number; diaVencimento: number; contaPagamentoPadraoId: string | null }
  ): Observable<void> {
    return this.http.put<void>(`${this.base}/api/cartoes/${id}`, payload);
  }

  alterarLimiteCartao(id: string, novoLimite: number): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/cartoes/${id}/limite`, { novoLimite });
  }

  listarFaturas(
    cartaoId: string,
    ano?: number,
    mes?: number,
    incluirFuturasVazias = true,
    mesesFuturos = 12
  ): Observable<FaturaCartaoDto[]> {
    let params = new HttpParams()
      .set('incluirFuturasVazias', incluirFuturasVazias)
      .set('mesesFuturos', mesesFuturos);
    if (ano) params = params.set('ano', ano);
    if (mes) params = params.set('mes', mes);
    return this.http.get<FaturaCartaoDto[]>(`${this.base}/api/cartoes/${cartaoId}/faturas`, { params });
  }

  registrarGastoCartao(payload: {
    descricao: string;
    valor: number;
    cartaoId: string;
    categoriaId: string;
    data: string;
    parcelas: number;
  }): Observable<unknown> {
    return this.http.post(`${this.base}/api/cartoes/gastos`, payload);
  }

  fecharFatura(faturaId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/cartoes/faturas/${faturaId}/fechar`, {});
  }

  pagarFatura(faturaId: string, payload: { contaId: string; dataPagamento: string }): Observable<void> {
    return this.http.post<void>(`${this.base}/api/cartoes/faturas/${faturaId}/pagar`, payload);
  }

  estornarPagamentoFatura(faturaId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/cartoes/faturas/${faturaId}/estornar-pagamento`, {});
  }

  listarTransacoesMes(ano: number, mes: number): Observable<ListarTransacoesDoMesResponse> {
    return this.http.get<ListarTransacoesDoMesResponse>(`${this.base}/api/transacoes/${ano}/${mes}`);
  }

  registrarDespesa(payload: {
    descricao: string;
    valor: number;
    contaId: string;
    categoriaId: string;
    data: string;
    estaPago: boolean;
    metodo: number;
  }): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.base}/api/transacoes/despesas`, payload);
  }

  registrarReceita(payload: {
    descricao: string;
    valor: number;
    contaId: string;
    data: string;
    estaRecebido: boolean;
    categoriaId: string | null;
  }): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.base}/api/transacoes/receitas`, payload);
  }

  editarTransacao(
    id: string,
    payload: {
      descricao: string;
      valor: number;
      data: string;
      contaId: string | null;
      categoriaId: string | null;
      aplicarAosFuturos: boolean;
      quantidadeMesesFrente: number | null;
    }
  ): Observable<{ quantidadeAtualizada: number }> {
    return this.http.put<{ quantidadeAtualizada: number }>(`${this.base}/api/transacoes/${id}`, payload);
  }

  confirmarTransacao(id: string, dataEfetivacao?: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/transacoes/${id}/confirmar`, { dataEfetivacao: dataEfetivacao ?? null });
  }

  estornarTransacao(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/transacoes/${id}/estornar`, {});
  }

  excluirTransacao(id: string, excluirParcelasEmAberto = false): Observable<{ quantidadeExcluida: number; quantidadePreservadaPorFaturaPaga: number }> {
    return this.http.delete<{ quantidadeExcluida: number; quantidadePreservadaPorFaturaPaga: number }>(
      `${this.base}/api/transacoes/${id}`,
      { params: new HttpParams().set('excluirParcelasEmAberto', excluirParcelasEmAberto) }
    );
  }

  listarTransferencias(): Observable<TransferenciaDto[]> {
    return this.http.get<TransferenciaDto[]>(`${this.base}/api/transferencias`);
  }

  realizarTransferencia(payload: {
    descricao: string;
    valor: number;
    contaOrigemId: string;
    contaDestinoId: string;
    data: string;
  }): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.base}/api/transferencias`, payload);
  }

  excluirTransferencia(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/api/transferencias/${id}`);
  }

  listarRecorrentes(): Observable<DespesaRecorrenteDto[]> {
    return this.http.get<DespesaRecorrenteDto[]>(`${this.base}/api/despesas-recorrentes`);
  }

  criarRecorrente(payload: {
    descricao: string;
    valorEstimado: number;
    diaVencimento: number;
    categoriaId: string | null;
    contaPadraoId: string | null;
    metodo: number;
    cartaoPadraoId: string | null;
    totalParcelas: number | null;
    anoInicio: number | null;
    mesInicio: number | null;
    tipo: number;
  }): Observable<DespesaRecorrenteDto> {
    return this.http.post<DespesaRecorrenteDto>(`${this.base}/api/despesas-recorrentes`, payload);
  }

  editarRecorrente(
    id: string,
    payload: {
      descricao: string;
      valorEstimado: number;
      diaVencimento: number;
      categoriaId: string | null;
      contaPadraoId: string | null;
      metodo: number;
      cartaoPadraoId: string | null;
      tipo: number;
    }
  ): Observable<DespesaRecorrenteDto> {
    return this.http.put<DespesaRecorrenteDto>(`${this.base}/api/despesas-recorrentes/${id}`, payload);
  }

  desativarRecorrente(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/despesas-recorrentes/${id}/desativar`, {});
  }

  reativarRecorrente(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/despesas-recorrentes/${id}/reativar`, {});
  }

  gerarDespesasMes(mes: number, ano: number): Observable<GerarDespesasDoMesResponse> {
    return this.http.post<GerarDespesasDoMesResponse>(`${this.base}/api/despesas-recorrentes/gerar-mes`, { mes, ano });
  }

  listarInvestimentos(): Observable<InvestimentoDto[]> {
    return this.http.get<InvestimentoDto[]>(`${this.base}/api/investimentos`);
  }

  criarInvestimento(payload: {
    nome: string;
    saldoInicial: number;
    meta: number | null;
    dataMeta: string | null;
    descricao: string | null;
  }): Observable<InvestimentoDto> {
    return this.http.post<InvestimentoDto>(`${this.base}/api/investimentos`, payload);
  }

  editarInvestimento(id: string, payload: {
    nome: string;
    descricao: string | null;
    meta: number | null;
    dataMeta: string | null;
  }): Observable<InvestimentoDto> {
    return this.http.put<InvestimentoDto>(`${this.base}/api/investimentos/${id}`, payload);
  }

  excluirInvestimento(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/api/investimentos/${id}`);
  }

  aportarInvestimento(id: string, payload: { valor: number; data: string; contaId: string | null; observacao: string | null }): Observable<void> {
    return this.http.post<void>(`${this.base}/api/investimentos/${id}/aportes`, payload);
  }

  resgatarInvestimento(id: string, payload: { valor: number; data: string; contaId: string | null; observacao: string | null }): Observable<void> {
    return this.http.post<void>(`${this.base}/api/investimentos/${id}/resgates`, payload);
  }

  atualizarSaldoInvestimento(id: string, payload: { novoSaldoAtual: number; data: string; observacao: string | null }): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/investimentos/${id}/saldo`, payload);
  }

  listarDividas(): Observable<DividaDto[]> {
    return this.http.get<DividaDto[]>(`${this.base}/api/dividas`);
  }

  criarDivida(payload: {
    nome: string;
    valorTotalComJuros: number;
    totalParcelas: number;
    valorParcela: number;
    valorRealSemJuros: number | null;
    dataInicio: string | null;
    diaVencimento: number;
    saldoDevedorRealAtual: number | null;
  }): Observable<DividaDto> {
    return this.http.post<DividaDto>(`${this.base}/api/dividas`, payload);
  }

  pagarParcelaDivida(
    dividaId: string,
    numeroParcela: number,
    payload: { valorPago: number; dataPagamento: string; antecipada: boolean; contaId: string | null; categoriaId: string | null }
  ): Observable<ParcelaDividaDto> {
    return this.http.post<ParcelaDividaDto>(`${this.base}/api/dividas/${dividaId}/parcelas/${numeroParcela}/pagar`, payload);
  }

  atualizarSaldoRealDivida(dividaId: string, saldoDevedorRealAtual: number | null): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/dividas/${dividaId}/saldo-real`, { saldoDevedorRealAtual });
  }

  alterarSenha(senhaAtual: string, novaSenha: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/auth/alterar-senha`, { senhaAtual, novaSenha });
  }

  listarUsuarios(): Observable<UsuarioDto[]> {
    return this.http.get<UsuarioDto[]>(`${this.base}/api/auth/usuarios`);
  }

  cadastrarUsuario(payload: {
    nome: string;
    email: string;
    senha: string;
    admin: boolean;
    podeUsarHomologacao: boolean;
  }): Observable<UsuarioDto> {
    return this.http.post<UsuarioDto>(`${this.base}/api/auth/usuarios`, payload);
  }
}
