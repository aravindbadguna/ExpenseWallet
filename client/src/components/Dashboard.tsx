import { useState } from 'react';
import { isAxiosError } from 'axios';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Wallet,
  Send,
  Receipt,
  CheckCircle2,
  XCircle,
  LogOut,
  ArrowUpRight,
  ArrowDownLeft,
  ShieldCheck,
  Paperclip,
  Upload,
} from 'lucide-react';
import { http } from '../api/http';
import type {
  AuthResponse,
  ExpenseClaimResponse,
  PagedResult,
  WalletSummaryResponse,
} from '../types/api';

interface Props {
  user: AuthResponse;
  onLogout: () => void;
}

export function Dashboard({ user, onLogout }: Props) {
  const queryClient = useQueryClient();

  const [receiverUserId, setReceiverUserId] = useState('');
  const [transferAmount, setTransferAmount] = useState('');
  const [transferError, setTransferError] = useState<string | null>(null);

  const [title, setTitle] = useState('');
  const [category, setCategory] = useState('Travel');
  const [expenseAmount, setExpenseAmount] = useState('');

  const [page, setPage] = useState(1);
  const pageSize = 10;

  const walletQuery = useQuery({
    queryKey: ['wallet'],
    queryFn: async () => (await http.get<WalletSummaryResponse>('/wallets/me')).data,
  });

  const expensesQuery = useQuery({
    queryKey: ['expenses', page, pageSize],
    queryFn: async () =>
      (
        await http.get<PagedResult<ExpenseClaimResponse>>('/expenses', {
          params: { page, pageSize },
        })
      ).data,
    placeholderData: (prev) => prev,
  });

  const transferMutation = useMutation({
    mutationFn: async () => {
      const { data } = await http.post('/wallets/transfer', {
        receiverUserId: Number(receiverUserId),
        amount: Number(transferAmount),
        idempotencyKey: crypto.randomUUID(),
      });
      return data;
    },
    onSuccess: () => {
      setReceiverUserId('');
      setTransferAmount('');
      setTransferError(null);
      queryClient.invalidateQueries({ queryKey: ['wallet'] });
    },
    onError: (err: unknown) => {
      if (isAxiosError<{ detail?: string }>(err)) {
        setTransferError(err.response?.data?.detail ?? 'Transfer failed.');
      } else {
        setTransferError('Transfer failed.');
      }
    },
  });

  const submitExpenseMutation = useMutation({
    mutationFn: async () => {
      const { data } = await http.post('/expenses', {
        title,
        category,
        amount: Number(expenseAmount),
      });
      return data;
    },
    onSuccess: () => {
      setTitle('');
      setExpenseAmount('');
      setPage(1);
      queryClient.invalidateQueries({ queryKey: ['expenses'] });
    },
  });

  const reviewMutation = useMutation({
    mutationFn: async ({ id, action }: { id: number; action: 'approve' | 'reject' }) => {
      const body = action === 'reject' ? { reason: 'Does not meet policy guidelines.' } : undefined;
      await http.post(`/expenses/${id}/${action}`, body);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['expenses'] });
      queryClient.invalidateQueries({ queryKey: ['wallet'] });
    },
  });

const uploadReceiptMutation = useMutation({
  mutationFn: async ({ id, file }: { id: number; file: File }) => {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await http.post<ExpenseClaimResponse>(
      `/expenses/${id}/receipt`,
      formData,
      {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
        transformRequest: [(data) => data],
      }
    );
    return data;
  },
  onSuccess: () => {
    queryClient.invalidateQueries({ queryKey: ['expenses'] });
  },
});

  const handleViewReceipt = async (claimId: number) => {
    const response = await http.get(`/expenses/${claimId}/receipt`, {
      responseType: 'blob',
    });
    const blobUrl = URL.createObjectURL(response.data);
    window.open(blobUrl, '_blank', 'noopener,noreferrer');
    setTimeout(() => URL.revokeObjectURL(blobUrl), 60_000);
  };

  const statusBadge = (status: ExpenseClaimResponse['status']) => {
    const styles = {
      Pending: 'bg-amber-50 text-amber-700 border-amber-200',
      Approved: 'bg-emerald-50 text-emerald-700 border-emerald-200',
      Rejected: 'bg-red-50 text-red-700 border-red-200',
    };
    return (
      <span className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-medium ${styles[status]}`}>
        {status}
      </span>
    );
  };

  const claims = expensesQuery.data?.items ?? [];

  return (
    <div className="min-h-screen bg-slate-50">
      {/* Top Navbar */}
      <nav className="bg-white border-b border-slate-200 sticky top-0 z-10">
        <div className="max-w-6xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="p-2 bg-indigo-600 text-white rounded-lg">
              <Wallet className="w-5 h-5" />
            </div>
            <span className="font-bold text-lg text-slate-900">ExpenseWallet</span>
          </div>

          <div className="flex items-center gap-4">
            <div className="text-right hidden sm:block">
              <div className="text-sm font-medium text-slate-900">{user.fullName}</div>
              <div className="text-xs text-slate-500 flex items-center justify-end gap-1">
                <span>ID #{user.userId}</span>
                <span>&bull;</span>
                <span className="inline-flex items-center gap-0.5 font-medium text-indigo-600">
                  {user.role === 'Manager' && <ShieldCheck className="w-3.5 h-3.5" />}
                  {user.role}
                </span>
              </div>
            </div>
            <button
              onClick={onLogout}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 bg-white hover:bg-slate-50 px-3 py-1.5 text-sm font-medium text-slate-700 transition cursor-pointer"
            >
              <LogOut className="w-4 h-4" />
              Logout
            </button>
          </div>
        </div>
      </nav>

      <main className="max-w-6xl mx-auto px-4 sm:px-6 py-8 space-y-8">
        {/* Top Summary & Instant Transfer Grid */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          {/* Balance Card */}
          <section className="bg-gradient-to-br from-slate-900 to-indigo-950 text-white rounded-2xl p-6 shadow-md flex flex-col justify-between">
            <div className="flex items-center justify-between">
              <span className="text-sm font-medium text-indigo-200">Available Wallet Balance</span>
              <span className="text-xs bg-white/10 px-2.5 py-1 rounded-full text-indigo-100">
                Wallet #{walletQuery.data?.walletId ?? '—'}
              </span>
            </div>

            <div className="my-6">
              {walletQuery.isLoading ? (
                <div className="h-10 w-48 bg-white/10 animate-pulse rounded-lg" />
              ) : (
                <div className="text-4xl font-bold tracking-tight">
                  ₹{walletQuery.data?.balance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
              )}
            </div>

            <p className="text-xs text-indigo-300">
              Protected by optimistic concurrency &amp; idempotent ledger keys.
            </p>
          </section>

          {/* Instant Peer Transfer Card */}
          <section className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm">
            <div className="flex items-center gap-2 mb-4">
              <Send className="w-5 h-5 text-indigo-600" />
              <h2 className="text-base font-semibold text-slate-900">Instant Wallet Transfer</h2>
            </div>

            {transferError && (
              <div className="mb-3 rounded-lg bg-red-50 border border-red-200 px-3 py-2 text-xs text-red-700">
                {transferError}
              </div>
            )}

            <form
              onSubmit={(e) => {
                e.preventDefault();
                transferMutation.mutate();
              }}
              className="space-y-4"
            >
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-600 mb-1">Recipient User ID</label>
                  <input
                    type="number"
                    placeholder="e.g. 2"
                    value={receiverUserId}
                    onChange={(e) => setReceiverUserId(e.target.value)}
                    required
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-600 mb-1">Amount (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    placeholder="0.00"
                    value={transferAmount}
                    onChange={(e) => setTransferAmount(e.target.value)}
                    required
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                  />
                </div>
              </div>

              <button
                type="submit"
                disabled={transferMutation.isPending}
                className="w-full sm:w-auto inline-flex items-center justify-center gap-2 rounded-lg bg-indigo-600 hover:bg-indigo-700 disabled:opacity-60 text-white font-medium px-5 py-2 text-sm transition cursor-pointer"
              >
                <Send className="w-4 h-4" />
                {transferMutation.isPending ? 'Processing Transfer...' : 'Send Funds'}
              </button>
            </form>
          </section>
        </div>

        {/* Expense Claims Section */}
        <section className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm">
          <div className="flex items-center gap-2 mb-5">
            <Receipt className="w-5 h-5 text-indigo-600" />
            <h2 className="text-base font-semibold text-slate-900">
              {user.role === 'Manager' ? 'Team Expense Claims & Approvals' : 'My Expense Claims'}
            </h2>
          </div>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              submitExpenseMutation.mutate();
            }}
            className="grid grid-cols-1 sm:grid-cols-12 gap-3 mb-6 pb-6 border-b border-slate-100"
          >
            <input
              placeholder="Expense description (e.g., Client Dinner)"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              required
              className="sm:col-span-5 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
            />
            <select
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              className="sm:col-span-3 rounded-lg border border-slate-300 px-3 py-2 text-sm bg-white focus:border-indigo-500 focus:outline-none"
            >
              <option value="Travel">Travel</option>
              <option value="Meals">Meals</option>
              <option value="Software">Software</option>
              <option value="Equipment">Equipment</option>
            </select>
            <input
              type="number"
              step="0.01"
              min="0.01"
              placeholder="Amount (₹)"
              value={expenseAmount}
              onChange={(e) => setExpenseAmount(e.target.value)}
              required
              className="sm:col-span-2 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
            />
            <button
              type="submit"
              disabled={submitExpenseMutation.isPending}
              className="sm:col-span-2 rounded-lg bg-slate-900 hover:bg-slate-800 disabled:opacity-60 text-white font-medium px-4 py-2 text-sm transition cursor-pointer"
            >
              Submit
            </button>
          </form>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-xs uppercase text-slate-500">
                  <th className="py-3 pr-4">Employee</th>
                  <th className="py-3 pr-4">Title</th>
                  <th className="py-3 pr-4">Category</th>
                  <th className="py-3 pr-4">Amount</th>
                  <th className="py-3 pr-4">Status</th>
                  <th className="py-3 pr-4">Receipt</th>
                  {user.role === 'Manager' && <th className="py-3 text-right">Review</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {claims.length === 0 && (
                  <tr>
                    <td colSpan={user.role === 'Manager' ? 7 : 6} className="py-6 text-center text-slate-400">
                      No expense claims recorded yet.
                    </td>
                  </tr>
                )}
                {claims.map((claim) => (
                  <tr key={claim.id} className="hover:bg-slate-50/70">
                    <td className="py-3.5 pr-4 font-medium text-slate-900">{claim.employeeName}</td>
                    <td className="py-3.5 pr-4 text-slate-700">{claim.title}</td>
                    <td className="py-3.5 pr-4 text-slate-500">{claim.category}</td>
                    <td className="py-3.5 pr-4 font-medium text-slate-900">₹{claim.amount.toFixed(2)}</td>
                    <td className="py-3.5 pr-4">{statusBadge(claim.status)}</td>
                    <td className="py-3.5 pr-4">
                      <div className="inline-flex items-center gap-2">
                        {claim.receiptFileName && (
                          <button
                            type="button"
                            onClick={() => handleViewReceipt(claim.id)}
                            className="inline-flex items-center gap-1 rounded-md border border-slate-300 bg-white hover:bg-slate-50 px-2 py-1 text-xs font-medium text-slate-700 cursor-pointer"
                            title={claim.receiptFileName}
                          >
                            <Paperclip className="w-3.5 h-3.5" />
                            View
                          </button>
                        )}
                        {claim.status === 'Pending' &&
                          (claim.employeeUserId === user.userId) && (
                            <label className="inline-flex items-center gap-1 rounded-md border border-indigo-200 bg-indigo-50 hover:bg-indigo-100 px-2 py-1 text-xs font-medium text-indigo-700 cursor-pointer">
                              <Upload className="w-3.5 h-3.5" />
                              {uploadReceiptMutation.isPending ? 'Uploading...' : claim.receiptFileName ? 'Replace' : 'Upload'}
                              <input
                                type="file"
                                accept=".jpg,.jpeg,.png,.pdf"
                                className="hidden"
                                onChange={(e) => {
                                  const file = e.target.files?.[0];
                                  if (file) {
                                    uploadReceiptMutation.mutate({ id: claim.id, file });
                                  }
                                  e.target.value = '';
                                }}
                              />
                            </label>
                          )}
                      </div>
                    </td>
                    {user.role === 'Manager' && (
                      <td className="py-3.5 text-right">
                        {claim.status === 'Pending' && claim.employeeUserId !== user.userId ? (
                          <div className="inline-flex gap-2">
                            <button
                              onClick={() => reviewMutation.mutate({ id: claim.id, action: 'approve' })}
                              disabled={reviewMutation.isPending}
                              className="inline-flex items-center gap-1 rounded-md bg-emerald-600 hover:bg-emerald-700 text-white px-2.5 py-1 text-xs font-medium cursor-pointer"
                            >
                              <CheckCircle2 className="w-3.5 h-3.5" />
                              Approve
                            </button>
                            <button
                              onClick={() => reviewMutation.mutate({ id: claim.id, action: 'reject' })}
                              disabled={reviewMutation.isPending}
                              className="inline-flex items-center gap-1 rounded-md bg-white border border-red-300 hover:bg-red-50 text-red-700 px-2.5 py-1 text-xs font-medium cursor-pointer"
                            >
                              <XCircle className="w-3.5 h-3.5" />
                              Reject
                            </button>
                          </div>
                        ) : (
                          <span className="text-xs text-slate-400">—</span>
                        )}
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {expensesQuery.data && expensesQuery.data.totalPages > 1 && (
            <div className="mt-4 flex items-center justify-between border-t border-slate-100 pt-4 text-sm text-slate-600">
              <span>
                Page {expensesQuery.data.page} of {expensesQuery.data.totalPages} ({expensesQuery.data.totalCount} total)
              </span>
              <div className="flex gap-2">
                <button
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={!expensesQuery.data.hasPreviousPage || expensesQuery.isFetching}
                  className="rounded-lg border border-slate-300 bg-white hover:bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-700 disabled:opacity-50 cursor-pointer disabled:cursor-not-allowed"
                >
                  Previous
                </button>
                <button
                  onClick={() => setPage((p) => p + 1)}
                  disabled={!expensesQuery.data.hasNextPage || expensesQuery.isFetching}
                  className="rounded-lg border border-slate-300 bg-white hover:bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-700 disabled:opacity-50 cursor-pointer disabled:cursor-not-allowed"
                >
                  Next
                </button>
              </div>
            </div>
          )}
        </section>

        {/* Transaction Ledger */}
        <section className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm">
          <h2 className="text-base font-semibold text-slate-900 mb-4">Recent Wallet Ledger</h2>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-xs uppercase text-slate-500">
                  <th className="py-3 pr-4">Direction</th>
                  <th className="py-3 pr-4">Counterparty</th>
                  <th className="py-3 pr-4">Amount</th>
                  <th className="py-3">Timestamp</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {walletQuery.data?.recentTransactions.length === 0 && (
                  <tr>
                    <td colSpan={4} className="py-6 text-center text-slate-400">
                      No wallet transfers yet.
                    </td>
                  </tr>
                )}
                {walletQuery.data?.recentTransactions.map((tx) => (
                  <tr key={tx.id} className="hover:bg-slate-50/70">
                    <td className="py-3.5 pr-4">
                      {tx.direction === 'CREDIT' ? (
                        <span className="inline-flex items-center gap-1 text-emerald-700 font-medium">
                          <ArrowDownLeft className="w-4 h-4" /> CREDIT
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 text-rose-700 font-medium">
                          <ArrowUpRight className="w-4 h-4" /> DEBIT
                        </span>
                      )}
                    </td>
                    <td className="py-3.5 pr-4 text-slate-800">{tx.counterpartyName}</td>
                    <td className={`py-3.5 pr-4 font-semibold ${tx.direction === 'CREDIT' ? 'text-emerald-700' : 'text-slate-900'}`}>
                      {tx.direction === 'CREDIT' ? '+' : '-'}₹{tx.amount.toFixed(2)}
                    </td>
                    <td className="py-3.5 text-slate-500">{new Date(tx.createdAtUtc).toLocaleString()}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      </main>
    </div>
  );
}