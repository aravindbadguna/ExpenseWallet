export interface AuthResponse {
  userId: number;
  fullName: string;
  email: string;
  role: 'Employee' | 'Manager';
  accessToken: string;
}

export interface WalletTransactionDto {
  id: number;
  direction: 'DEBIT' | 'CREDIT';
  counterpartyUserId: number;
  counterpartyName: string;
  amount: number;
  createdAtUtc: string;
}

export interface WalletSummaryResponse {
  walletId: number;
  balance: number;
  recentTransactions: WalletTransactionDto[];
}

export interface ExpenseClaimResponse {
  id: number;
  employeeUserId: number;
  employeeName: string;
  title: string;
  category: string;
  amount: number;
  status: 'Pending' | 'Approved' | 'Rejected';
  rejectionReason: string | null;
  createdAtUtc: string;
  reviewedAtUtc: string | null;
  receiptFileName?: string | null;
}
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}