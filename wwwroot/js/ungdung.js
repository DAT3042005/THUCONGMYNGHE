// Khóa nút sau khi gửi form để tránh bấm hai lần
document.querySelectorAll('form').forEach(form => form.addEventListener('submit', event => {
  // Không khóa nút khi submit bị hủy (vd. confirm() trả về false) hoặc khi gửi bằng nút formaction khác.
  setTimeout(() => {
    if (event.defaultPrevented) return;
    const button = event.submitter || form.querySelector('button[type="submit"],button:not([type])');
    if (button && form.checkValidity()) {
      button.dataset.label = button.textContent;
      button.textContent = 'Đang xử lý…';
      button.disabled = true;
    }
  });
}));

// Hỏi lại trước khi nhân viên lưu trạng thái "Đã hủy" (form có data-cancel-status)
document.querySelectorAll('form[data-cancel-status]').forEach(form => form.addEventListener('submit', event => {
  const chosen = form.querySelector('input[name="status"]:checked');
  if (chosen && chosen.value === form.dataset.cancelStatus && !confirm('Hủy đơn này và hoàn lại tồn kho?')) {
    event.preventDefault();
  }
}));

// Đổi ảnh chính khi bấm ảnh nhỏ ở trang chi tiết sản phẩm
const mainPhoto = document.getElementById('main-photo');
document.querySelectorAll('.image-gallery .thumb').forEach(thumb => thumb.addEventListener('click', () => {
  if (!mainPhoto) return;
  mainPhoto.src = thumb.dataset.photo;
  document.querySelectorAll('.image-gallery .thumb').forEach(t => t.classList.toggle('active', t === thumb));
}));

// Trả lại trạng thái nút khi trình duyệt khôi phục trang từ bộ nhớ đệm (nút Back)
window.addEventListener('pageshow', e => {
  if (!e.persisted) return;
  document.querySelectorAll('button[data-label]').forEach(b => {
    b.textContent = b.dataset.label;
    b.disabled = false;
  });
});

// Nút Hiện/Ẩn mật khẩu cho mọi ô mật khẩu (đăng nhập, đăng ký, đổi mật khẩu, tạo tài khoản)
document.querySelectorAll('input[type="password"]').forEach(input => {
  // Bọc ô mật khẩu để đặt nút nằm bên trong, sát mép phải
  const wrap = document.createElement('span');
  wrap.className = 'password-field';
  input.parentNode.insertBefore(wrap, input);
  wrap.appendChild(input);

  const toggle = document.createElement('button');
  toggle.type = 'button'; // type="button" để bấm không gửi form
  toggle.className = 'password-toggle';
  toggle.textContent = 'Hiện';
  toggle.setAttribute('aria-label', 'Hiện mật khẩu');
  wrap.appendChild(toggle);

  toggle.addEventListener('click', () => {
    const show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    toggle.textContent = show ? 'Ẩn' : 'Hiện';
    toggle.setAttribute('aria-label', show ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
    input.focus();
  });
});
