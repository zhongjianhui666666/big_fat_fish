package com.bigfatfish.pet;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;

// One user-picked document, no gallery permissions or persistent URI grant.
public final class PhotoPicker extends Fragment {
    private static volatile byte[] photo;
    private static volatile int state;
    public static int status(){return state;}
    public static byte[] take(){byte[] data=photo;photo=null;state=0;return data;}
    private static String exporting;
    public static void document(Activity a){launch(a,82);}
    public static void exportJson(Activity a,String text){exporting=text;launch(a,83);}
    public static void open(Activity a){launch(a,81);}
    private static void launch(Activity a,int code){
        state=1;
        a.runOnUiThread(()->{
            try{
                PhotoPicker picker=new PhotoPicker();
                a.getFragmentManager().beginTransaction().add(picker,"chatPhoto").commitNow();
                Intent i=new Intent(code==83?Intent.ACTION_CREATE_DOCUMENT:Intent.ACTION_GET_CONTENT)
                    .setType(code==81?"image/*":"application/json").addCategory(Intent.CATEGORY_OPENABLE);
                if(code==83)i.putExtra(Intent.EXTRA_TITLE,"BigFatFish.json");
                picker.startActivityForResult(i,code);
            }catch(Exception e){state=-1;}
        });
    }
    @Override public void onActivityResult(int code,int result,Intent data){
        Activity a=getActivity();
        String payload=exporting;exporting=null;
        if(a==null||result!=Activity.RESULT_OK||data==null||data.getData()==null)state=0;
        else new Thread(()->{
            try{
                Uri uri=data.getData();
                if(!"content".equals(uri.getScheme()))throw new Exception();
                if(code==83){
                    try(java.io.OutputStream out=a.getContentResolver().openOutputStream(uri,"wt")){
                        out.write(payload.getBytes("UTF-8"));
                    }
                    photo=new byte[0];state=2;return;
                }
                if(code==82){
                    ByteArrayOutputStream buffer=new ByteArrayOutputStream();
                    try(InputStream in=a.getContentResolver().openInputStream(uri)){
                        byte[] chunk=new byte[8192];int count;
                        while((count=in.read(chunk))!=-1){
                            if(buffer.size()+count>64*1024*1024)throw new Exception();
                            buffer.write(chunk,0,count);
                        }
                    }
                    photo=buffer.toByteArray();state=2;return;
                }
                BitmapFactory.Options o=new BitmapFactory.Options();
                o.inJustDecodeBounds=true;
                try(InputStream in=a.getContentResolver().openInputStream(uri)){BitmapFactory.decodeStream(in,null,o);}
                int side=Math.max(o.outWidth,o.outHeight);
                if(o.outWidth<=0||o.outHeight<=0||side>40000)throw new Exception();
                o.inSampleSize=1;
                while(side/o.inSampleSize>2200)o.inSampleSize*=2;
                o.inJustDecodeBounds=false;
                Bitmap b;
                try(InputStream in=a.getContentResolver().openInputStream(uri)){b=BitmapFactory.decodeStream(in,null,o);}
                int angle=0;
                try(InputStream in=a.getContentResolver().openInputStream(uri)){
                    int exif=new ExifInterface(in).getAttributeInt(ExifInterface.TAG_ORIENTATION,1);
                    angle=exif==6?90:exif==8?270:exif==3?180:0;
                }catch(Exception ignored){}
                if(angle!=0){
                    Matrix m=new Matrix();m.postRotate(angle);
                    Bitmap rotated=Bitmap.createBitmap(b,0,0,b.getWidth(),b.getHeight(),m,true);b.recycle();b=rotated;
                }
                ByteArrayOutputStream output=new ByteArrayOutputStream();
                b.compress(Bitmap.CompressFormat.JPEG,94,output);b.recycle();
                photo=output.toByteArray();state=2;
            }catch(Exception e){state=-1;}
        }).start();
        if(a!=null)a.getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }
}
