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
    public static void open(Activity a){
        state=1;
        a.runOnUiThread(()->{
            try{
                PhotoPicker picker=new PhotoPicker();
                a.getFragmentManager().beginTransaction().add(picker,"chatPhoto").commitNow();
                Intent i=new Intent(Intent.ACTION_GET_CONTENT).setType("image/*").addCategory(Intent.CATEGORY_OPENABLE);
                picker.startActivityForResult(i,81);
            }catch(Exception e){state=-1;}
        });
    }
    @Override public void onActivityResult(int code,int result,Intent data){
        Activity a=getActivity();
        if(a==null||result!=Activity.RESULT_OK||data==null||data.getData()==null)state=0;
        else new Thread(()->{
            try{
                Uri uri=data.getData();
                if(!"content".equals(uri.getScheme()))throw new Exception();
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
