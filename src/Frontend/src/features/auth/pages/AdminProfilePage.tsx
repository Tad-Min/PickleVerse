import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import axios from 'axios';
import { adminApi } from '../../../api/adminApi';
import { useAuth } from '../../../context/AuthContext';
import { btnGhost, btnPrimary, card, fieldLabel, inputClass, notice } from '../../../shared/ui/adminStyles';
import type { AdminProfile } from '../../../types/api';

function requestError(error: unknown, fallback: string) {
  if (!axios.isAxiosError<{ message?: string; errors?: Record<string, string[]> }>(error)) return fallback;
  const details = error.response?.data;
  return details?.message || Object.values(details?.errors ?? {}).flat()[0] || fallback;
}

export function AdminProfilePage() {
  const { user } = useAuth();
  return user ? <ProfileForm key={user.userId} userId={user.userId} /> : null;
}

function ProfileForm({ userId }: { userId: string }) {
  const client = useQueryClient();
  const queryKey = ['admin-profile', userId];
  const query = useQuery({ queryKey, queryFn: ({ signal }) => adminApi.getOwnProfile(signal), gcTime: 0 });
  const [draft, setDraft] = useState<AdminProfile | null>(null);
  const save = useMutation({
    mutationFn: adminApi.saveOwnProfile,
    gcTime: 0,
    onSuccess: (saved) => {
      client.setQueryData(queryKey, saved);
      setDraft(null);
    },
  });
  const profile = draft ?? query.data;
  if (!profile) {
    return (
      <section className={`${card} max-w-3xl`} aria-label="Hồ sơ quản trị">
        {query.isError ? (
          <div className={notice('error')} role="alert">
            {requestError(query.error, 'Không thể tải hồ sơ quản trị.')}
            <button type="button" className={btnGhost} onClick={() => void query.refetch()}>Thử lại</button>
          </div>
        ) : <p className="text-sm text-muted-foreground" role="status">Đang tải hồ sơ…</p>}
      </section>
    );
  }

  const edit = <K extends keyof AdminProfile>(field: K, value: AdminProfile[K]) => {
    setDraft({ ...profile, [field]: value });
    if (save.isError || save.isSuccess) save.reset();
  };

  return (
    <form aria-label="Hồ sơ quản trị" className={`${card} max-w-3xl space-y-5`} onSubmit={(event) => {
      event.preventDefault();
      if (draft && !save.isPending) save.mutate(draft);
    }}>
      <fieldset disabled={save.isPending} className="grid min-w-0 gap-4 sm:grid-cols-2">
        <label className={`${fieldLabel} sm:col-span-2`}>
          <span>Họ tên <span className="text-muted-foreground">(bắt buộc)</span></span>
          <input className={inputClass} autoComplete="name" required maxLength={160} value={profile.fullName}
            onChange={(event) => edit('fullName', event.target.value)} />
        </label>
        <label className={fieldLabel}>
          <span>Ngày sinh</span>
          <input className={inputClass} type="date" autoComplete="bday" min="0001-01-01" max={new Date().toISOString().slice(0, 10)}
            value={profile.dateOfBirth ?? ''} onChange={(event) => edit('dateOfBirth', event.target.value || null)} />
        </label>
        <label className={fieldLabel}>
          <span>Giới tính</span>
          <select className={inputClass} value={profile.gender ?? ''}
            onChange={(event) => edit('gender', (event.target.value || null) as AdminProfile['gender'])}>
            <option value="">Không cung cấp</option>
            <option value="MALE">Nam</option>
            <option value="FEMALE">Nữ</option>
            <option value="OTHER">Khác</option>
          </select>
        </label>
        <label className={fieldLabel}>
          <span>Số điện thoại</span>
          <input className={inputClass} type="tel" autoComplete="tel" maxLength={32} value={profile.phoneNumber ?? ''}
            onChange={(event) => edit('phoneNumber', event.target.value || null)} />
        </label>
        <label className={`${fieldLabel} sm:col-span-2`}>
          <span>Địa chỉ</span>
          <textarea className={inputClass} autoComplete="street-address" rows={3} maxLength={500} value={profile.address ?? ''}
            onChange={(event) => edit('address', event.target.value || null)} />
        </label>
      </fieldset>
      {save.isError && <p className={notice('error')} role="alert">{requestError(save.error, 'Không thể lưu hồ sơ quản trị.')}</p>}
      {save.isSuccess && <p className={notice('success')} role="status">Đã lưu hồ sơ quản trị.</p>}
      <div className="flex justify-end">
        <button className={btnPrimary} type="submit" disabled={!draft || !profile.fullName.trim() || save.isPending}>
          {save.isPending ? 'Đang lưu…' : 'Lưu thay đổi'}
        </button>
      </div>
    </form>
  );
}
