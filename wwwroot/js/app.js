document.querySelectorAll('form').forEach(form=>form.addEventListener('submit',event=>{
  // Không khóa nút khi submit bị hủy (vd. confirm() trả về false) hoặc khi gửi bằng nút formaction khác.
  setTimeout(()=>{
    if(event.defaultPrevented)return;
    const button=event.submitter||form.querySelector('button[type="submit"],button:not([type])');
    if(button&&form.checkValidity()){button.dataset.label=button.textContent;button.textContent='Đang xử lý…';button.disabled=true;}
  });
}));
// Đổi ảnh chính khi bấm ảnh nhỏ ở trang chi tiết sản phẩm
const mainPhoto=document.getElementById('main-photo');
document.querySelectorAll('.image-gallery .thumb').forEach(thumb=>thumb.addEventListener('click',()=>{
  if(!mainPhoto)return;
  mainPhoto.src=thumb.dataset.photo;
  document.querySelectorAll('.image-gallery .thumb').forEach(t=>t.classList.toggle('active',t===thumb));
}));
// Trả lại trạng thái nút khi trình duyệt khôi phục trang từ bộ nhớ đệm (nút Back)
window.addEventListener('pageshow',e=>{if(e.persisted)document.querySelectorAll('button[data-label]').forEach(b=>{b.textContent=b.dataset.label;b.disabled=false;});});
