export const passwordRequirements = 'Dùng 6–72 ký tự trên bàn phím tiếng Anh, trừ khoảng trắng. Cần ít nhất 1 chữ và 1 số.';

export function isValidPassword(password: string) {
  return password.length >= 6 && password.length <= 72 && !/[^!-~]/.test(password)
    && /[A-Za-z]/.test(password) && /[0-9]/.test(password);
}
