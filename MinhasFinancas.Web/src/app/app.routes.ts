import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { CadastrosComponent } from './features/cadastros/cadastros.component';
import { CartoesComponent } from './features/cartoes/cartoes.component';
import { ContasComponent } from './features/contas/contas.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { DividasComponent } from './features/dividas/dividas.component';
import { LancamentosComponent } from './features/lancamentos/lancamentos.component';
import { ShellComponent } from './features/layout/shell.component';
import { LoginComponent } from './features/login/login.component';
import { RecorrentesComponent } from './features/recorrentes/recorrentes.component';
import { RelatoriosComponent } from './features/relatorios/relatorios.component';
import { ReservasComponent } from './features/reservas/reservas.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', component: DashboardComponent },
      { path: 'lancamentos', component: LancamentosComponent },
      { path: 'cartoes', component: CartoesComponent },
      { path: 'contas', component: ContasComponent },
      { path: 'recorrentes', component: RecorrentesComponent },
      { path: 'reservas', component: ReservasComponent },
      { path: 'dividas', component: DividasComponent },
      { path: 'relatorios', component: RelatoriosComponent },
      { path: 'cadastros', component: CadastrosComponent }
    ]
  },
  { path: '**', redirectTo: '' }
];
