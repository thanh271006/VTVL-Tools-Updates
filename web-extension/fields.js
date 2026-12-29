'use strict';
const fields = {
  unit_code:['Mã đơn vị','Ma don vi'], unit_name:['Tên đơn vị','Ten don vi','Đơn vị'],
  package_code:['Mã gói','Ma goi','Mã gói hồ sơ'], period:['Kỳ','Kỳ kê khai','Ky'],
  group:['Nhóm','Nhóm hồ sơ','Nhom'], version:['Phiên bản','Phiên bản hồ sơ','Phien ban']
};
const norm = value => String(value ?? '').normalize().trim().replace(/\s+/g,' ').toLocaleLowerCase('vi');
const column = label => Object.keys(fields).find(k=>[k,...fields[k]].some(a=>norm(a)===norm(label)));
function clean(item, where='') {
  const out = {};
  for(const key of Object.keys(fields)){
    const value = item[key] ?? '';
    if(key==='unit_name'){
      out[key]=typeof value==='string' && value.length<=180 && !/[\x00-\x1f\u202e]/.test(value) ? value.trim().normalize() : '';
      continue;
    }
    if (typeof value!=='string' || value.length>180 || /[\x00-\x1f\u202e]/.test(value))
      throw new Error(where+'Giá trị không hợp lệ: '+fields[key][0]+'. Dùng dạng văn bản.');
    out[key]=value.trim().normalize();
  }
  if(!out.unit_code && !out.package_code) throw new Error(where+'Cần mã đơn vị hoặc mã gói.');
  if(out.group && !/^[AB]$/i.test(out.group)) throw new Error(where+'Nhóm phải là A hoặc B.');
  return out;
}
function fromTable(lines) {
  if (!Array.isArray(lines) || !lines.length || lines.length>5001 || !Array.isArray(lines[0]))
    throw new Error('Cần tiêu đề và từ 1 đến 5.000 dòng.');
  const keys = lines[0].map(column);
  const used = keys.filter(Boolean);
  if(new Set(used).size!==used.length) throw new Error('Có tiêu đề trùng nhau.');
  if (used.length!==keys.length) throw new Error('Chỉ dùng cột theo mẫu web. Không nhập tệp chứa mật khẩu.');
  const seen=new Set(), output=[];
  lines.slice(1).forEach((row,i)=>{
    if(row.every(v=>!norm(v))) return;
    if(row.length!==keys.length) throw new Error('Sai số cột ở dòng '+(i+2));
    const item=clean(Object.fromEntries(keys.map((k,j)=>[k,row[j]])),'Dòng '+(i+2)+': ');
    const id=JSON.stringify(Object.entries(item).filter(([k])=>k!=='unit_name').map(([,x])=>norm(x)));
    if(seen.has(id)) throw new Error('Trùng định danh ở dòng '+(i+2));
    seen.add(id);output.push(item);
  });
  if(!output.length) throw new Error('Danh sách trống.');
  return output;
}
