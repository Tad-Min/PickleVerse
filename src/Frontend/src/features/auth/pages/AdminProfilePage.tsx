import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import axios from 'axios';
import { Pencil } from 'lucide-react';
import { adminApi } from '../../../api/adminApi';
import { useAuth } from '../../../context/AuthContext';
import { btnGhost, btnPrimary, card, fieldLabel, inputClass, notice } from '../../../shared/ui/adminStyles';
import type { AdminProfile } from '../../../types/api';

const genderLabel = { MALE: 'Nam', FEMALE: 'Nữ', OTHER: 'Khác' };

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
  const profile = query.data;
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
    setDraft((current) => current && { ...current, [field]: value });
    if (save.isError || save.isSuccess) save.reset();
  };

  if (!draft) {
    const fields = [
      { label: 'Họ tên', value: profile.fullName, wide: true },
      { label: 'Ngày sinh', value: profile.dateOfBirth?.split('-').reverse().join('/') },
      { label: 'Giới tính', value: profile.gender ? genderLabel[profile.gender] : null },
      { label: 'Số điện thoại', value: profile.phoneNumber },
      { label: 'Địa chỉ', value: profile.address, wide: true },
    ];

    return (
      <section className={`${card} max-w-3xl space-y-5`} aria-label="Hồ sơ quản trị">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-border pb-4">
          <h2 className="text-lg font-semibold text-foreground">Hồ sơ quản trị</h2>
          <button type="button" className={`${btnPrimary} inline-flex items-center gap-1.5`} onClick={() => {
            save.reset();
            setDraft({ ...profile });
          }}>
            <Pencil className="h-3.5 w-3.5" aria-hidden="true" /> Chỉnh sửa
          </button>
        </div>
        <dl className="grid gap-x-6 gap-y-5 sm:grid-cols-2">
          {fields.map(({ label, value, wide }) => (
            <div key={label} className={`min-w-0 ${wide ? 'sm:col-span-2' : ''}`}>
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className={`mt-1.5 whitespace-pre-wrap break-words text-sm ${value ? 'font-medium text-foreground' : 'text-muted-foreground'}`}>
                {value || 'Chưa cung cấp'}
              </dd>
            </div>
          ))}
        </dl>
        {save.isSuccess && <p className={notice('success')} role="status">Đã lưu hồ sơ quản trị.</p>}
      </section>
    );
  }

  const validPhone = /^[0-9]*$/.test(draft.phoneNumber ?? '');
  const hasChanges = Object.entries(draft).some(([key, value]) => profile[key as keyof AdminProfile] !== value);
  const canSave = hasChanges && !!draft.fullName.trim() && validPhone && !save.isPending;

  return (
    <form aria-label="Hồ sơ quản trị" className={`${card} max-w-3xl space-y-5`} onSubmit={(event) => {
      event.preventDefault();
      if (canSave) save.mutate(draft);
    }}>
      <h2 className="border-b border-border pb-4 text-lg font-semibold text-foreground">Chỉnh sửa hồ sơ</h2>
      <fieldset disabled={save.isPending} className="grid min-w-0 gap-4 sm:grid-cols-2">
        <label className={`${fieldLabel} sm:col-span-2`}>
          <span>Họ tên <span className="text-muted-foreground">(bắt buộc)</span></span>
          <input className={inputClass} autoComplete="name" required maxLength={160} value={draft.fullName}
            onChange={(event) => edit('fullName', event.target.value)} />
        </label>
        <label className={fieldLabel}>
          <span>Ngày sinh</span>
          <input className={inputClass} type="date" autoComplete="bday" min="0001-01-01" max={new Date().toISOString().slice(0, 10)}
            value={draft.dateOfBirth ?? ''} onChange={(event) => edit('dateOfBirth', event.target.value || null)} />
        </label>
        <label className={fieldLabel}>
          <span>Giới tính</span>
          <select className={inputClass} value={draft.gender ?? ''}
            onChange={(event) => edit('gender', (event.target.value || null) as AdminProfile['gender'])}>
            <option value="">Không cung cấp</option>
            <option value="MALE">Nam</option>
            <option value="FEMALE">Nữ</option>
            <option value="OTHER">Khác</option>
          </select>
        </label>
        <label className={fieldLabel}>
          <span>Số điện thoại</span>
          <input className={inputClass} type="tel" inputMode="numeric" autoComplete="tel" pattern="[0-9]*"
            maxLength={32} aria-invalid={!validPhone} value={draft.phoneNumber ?? ''}
            onChange={(event) => edit('phoneNumber', event.target.value.replace(/[^0-9]/g, '') || null)} />
          {!validPhone && <span className="block text-rose-600">Số điện thoại chỉ được chứa chữ số.</span>}
        </label>
        <label className={`${fieldLabel} sm:col-span-2`}>
          <span>Địa chỉ</span>
          <textarea className={inputClass} autoComplete="street-address" rows={3} maxLength={500} value={draft.address ?? ''}
            onChange={(event) => edit('address', event.target.value || null)} />
        </label>
      </fieldset>
      {save.isError && <p className={notice('error')} role="alert">{requestError(save.error, 'Không thể lưu hồ sơ quản trị.')}</p>}
      <div className="flex justify-end gap-2">
        <button className={btnGhost} type="button" disabled={save.isPending} onClick={() => {
          save.reset();
          setDraft(null);
        }}>Hủy</button>
        <button className={btnPrimary} type="submit" disabled={!canSave}>
          {save.isPending ? 'Đang lưu…' : 'Lưu thay đổi'}
        </button>
      </div>
    </form>
  );
}
